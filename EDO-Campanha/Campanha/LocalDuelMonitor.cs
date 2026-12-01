using System.Buffers.Binary;
using System.Collections.Concurrent;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;

// Read-only local EDOPro protocol observer. Never sends packets or logs hidden cards to bots.
internal record WireDeck(int[] MainExtra, int[] Side);
internal record WireStart(WireDeck? Player, WireDeck? Rival, string RivalName, int Hand, string Error);
internal record WireEvent(string Kind, WireStart? Start = null, string Message = "");
internal sealed class LocalDuelMonitor : IDisposable {
    readonly CancellationTokenSource stop = new();
    readonly Task worker;
    public readonly ConcurrentQueue<WireEvent> Events = new();
    public int Port {get;}
    public LocalDuelMonitor(int port) { Port=port; worker=Task.Run(Run); }
    public void Dispose(){stop.Cancel();} // worker owns the capture handle
    const string Lib="edocampaign_npcap";
    static LocalDuelMonitor(){NativeLibrary.SetDllImportResolver(typeof(LocalDuelMonitor).Assembly,(name,assembly,path)=>{
        if(name!=Lib)return IntPtr.Zero;
        string dll=Path.Combine(Environment.SystemDirectory,"Npcap","wpcap.dll");
        if(!File.Exists(dll))throw new DllNotFoundException("Instale Npcap (npcap.com) para ativar a validação automática.");
        var h=LoadLibraryEx(dll,IntPtr.Zero,0x100|0x1000); if(h==IntPtr.Zero)throw new DllNotFoundException("Não foi possível carregar Npcap.");return h;});}
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)] static extern IntPtr LoadLibraryEx(string file,IntPtr reserved,uint flags);
    [StructLayout(LayoutKind.Sequential)] struct Bpf {public uint len;public IntPtr insns;}
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern IntPtr pcap_open_live(string name,int snap,int promisc,int timeout,StringBuilder err);
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern int pcap_datalink(IntPtr p);
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern int pcap_compile(IntPtr p,out Bpf b,string filter,int optimize,uint netmask);
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern int pcap_setfilter(IntPtr p,ref Bpf b);
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern void pcap_freecode(ref Bpf b);
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern int pcap_next_ex(IntPtr p,out IntPtr hdr,out IntPtr data);
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern void pcap_close(IntPtr p);
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern IntPtr pcap_geterr(IntPtr p);
    static string Err(IntPtr p)=>Marshal.PtrToStringAnsi(pcap_geterr(p))??"erro de captura";
    // Linux/Wine: Npcap não existe. O script 2_ABRIR_CAMPANHA.sh roda tcpdump no Linux gravando um .pcap
    // e passa o caminho em EDOCAMP_PCAP; aqui lemos esse arquivo enquanto ele cresce.
    void Run(){string? pcapFile=Environment.GetEnvironmentVariable("EDOCAMP_PCAP");
        if(!string.IsNullOrEmpty(pcapFile)){RunFromFile(pcapFile);return;}
        RunNpcap();}
    void RunFromFile(string path){try{
        long startSec=DateTimeOffset.UtcNow.ToUnixTimeSeconds()-1; // ignora pacotes antigos do arquivo
        if(!File.Exists(path))throw new Exception("Captura tcpdump não encontrada. Abra a campanha pelo 2_ABRIR_CAMPANHA.sh.");
        using var fs=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete);
        var head=new byte[24]; if(!ReadExactly(fs,head))return;
        uint magic=BinaryPrimitives.ReadUInt32LittleEndian(head);
        if(magic!=0xa1b2c3d4&&magic!=0xa1b23c4d)throw new Exception("Arquivo de captura inválido.");
        int link=(int)BinaryPrimitives.ReadUInt32LittleEndian(head.AsSpan(20)); if(link!=0&&link!=1&&link!=108)throw new Exception("Formato loopback não suportado: "+link);
        var observer=new ProtocolObserver(Port,e=>Events.Enqueue(e)); Events.Enqueue(new("ready",Message:$"Monitor local ativo (tcpdump) • porta {Port}."));
        var rec=new byte[16];
        while(!stop.IsCancellationRequested){
            if(!ReadExactly(fs,rec))return;
            long sec=BinaryPrimitives.ReadUInt32LittleEndian(rec); int len=(int)BinaryPrimitives.ReadUInt32LittleEndian(rec.AsSpan(8));
            if(len<0||len>262144)throw new Exception("Captura corrompida.");
            var bytes=new byte[len]; if(!ReadExactly(fs,bytes))return;
            if(sec>=startSec&&len<=65535)observer.Packet(bytes,link);}
    }catch(Exception ex){if(!stop.IsCancellationRequested)Events.Enqueue(new("error",Message:ex.Message));}}
    // Lê n bytes, esperando o tcpdump escrever mais quando chega ao fim do arquivo.
    bool ReadExactly(FileStream fs,byte[] buf){int got=0;while(got<buf.Length){if(stop.IsCancellationRequested)return false;
        int n=fs.Read(buf,got,buf.Length-got);if(n==0){Thread.Sleep(50);continue;}got+=n;}return true;}
    void RunNpcap(){IntPtr p=IntPtr.Zero;try{
        var err=new StringBuilder(256); p=pcap_open_live(@"\Device\NPF_Loopback",65535,0,100,err);
        if(p==IntPtr.Zero)throw new Exception("Npcap loopback: "+err);
        int link=pcap_datalink(p); if(link!=0&&link!=1&&link!=108)throw new Exception("Formato loopback não suportado: "+link);
        string filter=$"tcp port {Port} and ((ip and src host 127.0.0.1 and dst host 127.0.0.1) or (ip6 and src host ::1 and dst host ::1))";
        if(pcap_compile(p,out var b,filter,1,0xffffffff)!=0)throw new Exception(Err(p));
        try{if(pcap_setfilter(p,ref b)!=0)throw new Exception(Err(p));}finally{pcap_freecode(ref b);}
        var observer=new ProtocolObserver(Port,e=>Events.Enqueue(e)); Events.Enqueue(new("ready",Message:$"Monitor local ativo • porta {Port}."));
        while(!stop.IsCancellationRequested){int rc=pcap_next_ex(p,out var hdr,out var data);if(rc==0)continue;if(rc<0)throw new Exception(Err(p));
            // pcap_pkthdr on Windows uses two 32-bit timeval fields followed by caplen.
            int len=Marshal.ReadInt32(hdr,8);if(len<=0||len>65535)continue;var bytes=new byte[len];Marshal.Copy(data,bytes,0,len);observer.Packet(bytes,link);}
    }catch(Exception ex){if(!stop.IsCancellationRequested)Events.Enqueue(new("error",Message:ex.Message));}finally{if(p!=IntPtr.Zero)pcap_close(p);}}
}

internal sealed class ProtocolObserver {
    readonly int port; readonly Action<WireEvent> emit;
    readonly Dictionary<string,Peer> peers=new();
    public ProtocolObserver(int port,Action<WireEvent> emit){this.port=port;this.emit=emit;}
    sealed class Direction {
        public bool Syn, Failed; public uint Next; public List<byte> Buffer=new();
        public void Feed(uint seq,bool syn,byte[] payload,Action<byte[]> frame){
            if(syn){if(Syn&&Next==unchecked(seq+1))return;Syn=true;Failed=false;Next=unchecked(seq+1);Buffer.Clear();seq=Next;}
            if(!Syn||Failed||payload.Length==0)return;
            int delta=unchecked((int)(seq-Next));if(delta>0){Failed=true;Buffer.Clear();return;} // fail closed on a missing segment
            int skip=-delta;if(skip>=payload.Length)return;if(skip<0){Failed=true;return;}
            Buffer.AddRange(payload.AsSpan(skip).ToArray());Next=unchecked(Next+(uint)(payload.Length-skip));
            while(Buffer.Count>=2){int size=Buffer[0]|Buffer[1]<<8;if(size==0){Failed=true;Buffer.Clear();return;}if(Buffer.Count<size+2)break;var f=Buffer.GetRange(2,size).ToArray();Buffer.RemoveRange(0,size+2);frame(f);}
        }
    }
    sealed class Peer {
        public Direction ToServer=new(),FromServer=new(); public bool Create,Host,Started,Closed,Joined,Ready; public int Seat=-1,Hand=5; public bool Single; public int LocalPlayer=-1; public WireDeck? Deck; public string Name="";
    }
    static ushort U16(byte[] b,int p)=>BinaryPrimitives.ReadUInt16BigEndian(b.AsSpan(p,2));
    static int I32(byte[] b,int p)=>BinaryPrimitives.ReadInt32LittleEndian(b.AsSpan(p,4));
    public void Packet(byte[] b,int link){
        int ip=link==1?14:4;if(b.Length<ip+20)return;int version=b[ip]>>4;int tcp,end;string family;
        if(version==4){int ihl=(b[ip]&15)*4;if(ihl<20||b[ip+9]!=6||U16(b,ip+6)%16384!=0)return;
            if(!b.AsSpan(ip+12,4).SequenceEqual(new byte[]{127,0,0,1})||!b.AsSpan(ip+16,4).SequenceEqual(new byte[]{127,0,0,1}))return;
            tcp=ip+ihl;end=ip+U16(b,ip+2);family="4";}
        else if(version==6){if(b.Length<ip+40||b[ip+6]!=6)return;var loop=IPAddress.IPv6Loopback.GetAddressBytes();if(!b.AsSpan(ip+8,16).SequenceEqual(loop)||!b.AsSpan(ip+24,16).SequenceEqual(loop))return;tcp=ip+40;end=tcp+U16(b,ip+4);family="6";}
        else return;
        if(end>b.Length||tcp+20>end)return;int src=U16(b,tcp),dst=U16(b,tcp+2);bool outgoing=dst==port;if(!outgoing&&src!=port)return;
        int hdr=(b[tcp+12]>>4)*4;if(hdr<20||tcp+hdr>end)return;bool syn=(b[tcp+13]&2)!=0, ack=(b[tcp+13]&16)!=0, fin=(b[tcp+13]&5)!=0;
        uint seq=BinaryPrimitives.ReadUInt32BigEndian(b.AsSpan(tcp+4,4));string key=family+":"+(outgoing?src:dst);
        if(outgoing&&syn&&!ack){if(!peers.TryGetValue(key,out var prev)||prev.Closed||!prev.ToServer.Syn||prev.ToServer.Next!=unchecked(seq+1))peers[key]=new();}
        if(!peers.TryGetValue(key,out var peer))return;
        var payload=b.AsSpan(tcp+hdr,end-tcp-hdr).ToArray();var direction=outgoing?peer.ToServer:peer.FromServer;
        direction.Feed(seq,syn,payload,f=>Frame(peer,outgoing,f));
        if(fin&&!peer.Closed){peer.Closed=true;if(peer.Host&&peer.Started)emit(new("closed"));}
        if(peers.Count>64)foreach(var k in peers.Where(x=>x.Value.Closed).Select(x=>x.Key).ToArray())peers.Remove(k);
    }
    void Frame(Peer peer,bool outgoing,byte[] f){if(f.Length==0)return;
        if(outgoing){switch(f[0]){
            case 0x10: if(f.Length==41)peer.Name=Encoding.Unicode.GetString(f,1,40).TrimEnd('\0');break;
            case 0x11: peer.Create=true;break;
            case 0x02: if(!peer.Ready)peer.Deck=ParseDeck(f);break;
            case 0x22: peer.Ready=true;break;
            case 0x23: peer.Ready=false;peer.Deck=null;break; // not ready: require another submitted deck
        }return;}
        switch(f[0]){
            case 0x12: // SToc JoinGame; offsets mirror WindBot OnJoinGame
                if(f.Length>=49&&I32(f,25)==unchecked((int)4043399681u)){
                    peer.Joined=true;peer.Hand=f[17];peer.Single=I32(f,33)==1&&I32(f,37)==1&&I32(f,41)==1;
                }break;
            case 0x02: if(f.Length>=2&&f[1]==2){peer.Ready=false;peer.Deck=null;}break; // deck error
            case 0x13: if(f.Length>=2){peer.Seat=f[1]&15;peer.Host=(f[1]>>4)!=0;}break;
            case 0x15: // actual server-confirmed start (before game messages)
                if(!peer.Create||!peer.Host||peer.Started)return;peer.Started=true;peer.LocalPlayer=-1;
                var rivals=peers.Values.Where(x=>x!=peer&&!x.Closed&&x.Joined&&x.Seat==1-peer.Seat&&!x.Host&&!x.ToServer.Failed&&!x.FromServer.Failed).ToArray();
                string reason=!peer.Joined||!peer.Single||peer.Seat<0||peer.Seat>1?"Apenas duelos locais 1x1, Best of 1.":peer.ToServer.Failed||peer.FromServer.Failed?"Fluxo incompleto.":rivals.Length!=1?"Não foi possível identificar um único adversário.":peer.Deck==null||rivals[0].Deck==null||!peer.Ready||!rivals[0].Ready?"Deck enviado à sala não capturado.":"";
                emit(new("start",new(peer.Deck,rivals.Length==1?rivals[0].Deck:null,rivals.Length==1?rivals[0].Name:"",peer.Hand,reason)));break;
            case 0x01: // STOC_GAME_MSG; MSG_START and MSG_WIN
                if(!peer.Host||!peer.Started||f.Length<3)break;
                if(f[1]==4)peer.LocalPlayer=(f[2]&15)==0?0:1;
                if(f[1]==5&&f[2]<=2){
                    if(peer.LocalPlayer>=0)emit(new("outcome",Message:f[2]==2?"DRAW":f[2]==peer.LocalPlayer?"WIN":"LOSS"));
                    peer.Started=false;emit(new("closed"));
                }break;
            case 0x16: if(peer.Host&&peer.Started){peer.Started=false;emit(new("closed"));}break;
        }
    }
    internal static WireDeck? ParseDeck(byte[] f){if(f.Length<9||f[0]!=2)return null;int m=I32(f,1),s=I32(f,5);if(m<0||m>999||s<0||s>999||f.Length!=9+4*(m+s))return null;var ids=new int[m+s];for(int i=0;i<ids.Length;i++){ids[i]=I32(f,9+4*i);if(ids[i]<=0)return null;}return new(ids[..m],ids[m..]);}
    // In-memory protocol smoke test (no driver or actual network required).
    internal static void SelfTest(){
        var events=new List<WireEvent>();var o=new ProtocolObserver(7911,events.Add);
        var seqs=new Dictionary<(int,bool),uint>();
        void Send(int client,bool outgoing,byte flags,byte[] payload){
            var key=(client,outgoing);uint seq=seqs.GetValueOrDefault(key,100u);int total=40+payload.Length;var packet=new byte[4+total];int ip=4,tcp=24;
            packet[ip]=0x45;packet[ip+9]=6;packet[ip+12]=127;packet[ip+15]=1;packet[ip+16]=127;packet[ip+19]=1;
            BinaryPrimitives.WriteUInt16BigEndian(packet.AsSpan(ip+2),(ushort)total);
            BinaryPrimitives.WriteUInt16BigEndian(packet.AsSpan(tcp),(ushort)(outgoing?client:7911));BinaryPrimitives.WriteUInt16BigEndian(packet.AsSpan(tcp+2),(ushort)(outgoing?7911:client));
            BinaryPrimitives.WriteUInt32BigEndian(packet.AsSpan(tcp+4),seq);packet[tcp+12]=0x50;packet[tcp+13]=flags;payload.CopyTo(packet,tcp+20);
            seqs[key]=unchecked(seq+(uint)payload.Length+((flags&2)!=0?1u:0u));o.Packet(packet,0);
        }
        void Frame(int client,bool outgoing,byte[] body,bool split=false){var b=new byte[body.Length+2];BinaryPrimitives.WriteUInt16LittleEndian(b,(ushort)body.Length);body.CopyTo(b,2);
            if(split){Send(client,outgoing,0x18,b[..3]);Send(client,outgoing,0x18,b[3..]);}else Send(client,outgoing,0x18,b);}
        byte[] Join(){var b=new byte[49];b[0]=0x12;b[17]=5;BinaryPrimitives.WriteUInt32LittleEndian(b.AsSpan(25),4043399681u);foreach(int off in new[]{33,37,41})BinaryPrimitives.WriteInt32LittleEndian(b.AsSpan(off),1);return b;}
        byte[] Deck(int count,int first){var b=new byte[9+4*count];b[0]=2;BinaryPrimitives.WriteInt32LittleEndian(b.AsSpan(1),count);for(int i=0;i<count;i++)BinaryPrimitives.WriteInt32LittleEndian(b.AsSpan(9+i*4),first+i);return b;}
        foreach(int c in new[]{45000,45001}){Send(c,true,2,Array.Empty<byte>());Send(c,false,0x12,Array.Empty<byte>());Frame(c,true,new byte[]{(byte)(c==45000?0x11:0x12)});Frame(c,false,Join());Frame(c,false,new byte[]{0x13,(byte)(c==45000?0x10:1)});Frame(c,true,Deck(c==45000?20:60,c),true);Frame(c,true,new byte[]{0x22});}
        Frame(45000,false,new byte[]{0x15});Frame(45000,false,new byte[]{1,4,0});Frame(45000,false,new byte[]{1,5,0});
        if(events.Count!=3||events[0].Start?.Error!=""||events[0].Start?.Player?.MainExtra.Length!=20||events[0].Start?.Rival?.MainExtra.Length!=60||events[1].Message!="WIN")throw new InvalidOperationException("Autoteste do monitor local falhou.");
        Frame(45000,false,new byte[]{0x15});if(events.Count!=4||events[3].Start?.Player?.MainExtra.Length!=20)throw new InvalidOperationException("Autoteste de revanche falhou.");
    }

}
