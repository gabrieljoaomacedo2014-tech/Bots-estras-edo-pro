using System.Buffers.Binary;
using System.Collections.Concurrent;
using System.Net;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Text;

// Read-only local EDOPro protocol observer. Never sends packets or logs hidden cards to bots.
internal record WireDeck(int[] MainExtra, int[] Side);
internal record WireStart(WireDeck? Player, WireDeck? Rival, string RivalName, int Hand, string Error, WireGroup? Group = null);
internal record WireEvent(string Kind, WireStart? Start = null, string Message = "");
internal record HostLobbySignal(string Kind,int ClientPort,DateTime Utc);
internal sealed class LocalDuelMonitor : IDisposable {
    readonly CancellationTokenSource stop = new();
    readonly Task worker;
    public readonly ConcurrentQueue<WireEvent> Events = new();
    public readonly ConcurrentQueue<HostLobbySignal> HostSignals = new();
    public int Port {get;}
    readonly string guestHost;
    public LocalDuelMonitor(int port,string guestHost="") { Port=port; this.guestHost=guestHost; worker=Task.Run(Run); }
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
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern int pcap_setnonblock(IntPtr p,int nonblock,StringBuilder err);
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern int pcap_datalink(IntPtr p);
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern int pcap_compile(IntPtr p,out Bpf b,string filter,int optimize,uint netmask);
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern int pcap_setfilter(IntPtr p,ref Bpf b);
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern void pcap_freecode(ref Bpf b);
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern int pcap_next_ex(IntPtr p,out IntPtr hdr,out IntPtr data);
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern void pcap_close(IntPtr p);
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern IntPtr pcap_geterr(IntPtr p);
    static string Err(IntPtr p)=>Marshal.PtrToStringAnsi(pcap_geterr(p))??"erro de captura";
    void Run(){var handles=new List<(IntPtr Handle,int Link)>();try{
        var networks=NetworkInterface.GetAllNetworkInterfaces().Where(n=>n.OperationalStatus==OperationalStatus.Up&&n.NetworkInterfaceType!=NetworkInterfaceType.Loopback).ToArray();
        var locals=networks.SelectMany(n=>n.GetIPProperties().UnicastAddresses).Select(a=>a.Address).Where(a=>a.AddressFamily==System.Net.Sockets.AddressFamily.InterNetwork).Select(a=>a.ToString()).ToHashSet();
        locals.Add("127.0.0.1");locals.Add("::1");
        bool Open(string name,string filter){IntPtr h=IntPtr.Zero;try{var err=new StringBuilder(256);h=pcap_open_live(name,65535,0,100,err);if(h==IntPtr.Zero)return false;
            int link=pcap_datalink(h);if(link!=0&&link!=1&&link!=108)return false;
            if(pcap_compile(h,out var b,filter,1,0xffffffff)!=0)return false;try{if(pcap_setfilter(h,ref b)!=0)return false;}finally{pcap_freecode(ref b);}
            if(pcap_setnonblock(h,1,err)!=0)return false;handles.Add((h,link));h=IntPtr.Zero;return true;
        }finally{if(h!=IntPtr.Zero)pcap_close(h);}}
        string loopFilter=$"tcp port {Port} and ((ip and src host 127.0.0.1 and dst host 127.0.0.1) or (ip6 and src host ::1 and dst host ::1))";
        if(guestHost==""&&!Open(@"\Device\NPF_Loopback",loopFilter))throw new Exception("Npcap loopback indisponível.");
        int lan=0;foreach(var n in networks){if(!n.GetIPProperties().UnicastAddresses.Any(a=>a.Address.AddressFamily==System.Net.Sockets.AddressFamily.InterNetwork))continue;
            var ips=n.GetIPProperties().UnicastAddresses.Where(a=>a.Address.AddressFamily==System.Net.Sockets.AddressFamily.InterNetwork).Select(a=>"host "+a.Address).ToArray();
            string filter=$"tcp port {Port} and ip and ({string.Join(" or ",ips)})"+(guestHost==""?"":" and host "+guestHost);
            if(Open(@"\Device\NPF_"+n.Id,filter))lan++;
        }
        if(guestHost!=""&&lan==0)throw new Exception("Nenhum adaptador IPv4 capturável (ZeroTier/LAN). Confira Npcap e a rede.");
        var observer=new ProtocolObserver(Port,e=>Events.Enqueue(e),locals,guestHost,GroupTcp.IsWindBot,signal=>{HostSignals.Enqueue(signal);while(HostSignals.Count>64)HostSignals.TryDequeue(out _);});
        Events.Enqueue(new("ready",Message:guestHost==""?$"Monitor anfitrião • porta {Port} • {lan} adaptador(es) LAN.":$"Monitor convidado • {guestHost}:{Port} • {lan} adaptador(es)."));
        while(!stop.IsCancellationRequested){bool any=false;foreach(var h in handles){for(int i=0;i<64;i++){int rc=pcap_next_ex(h.Handle,out var hdr,out var data);if(rc==0)break;if(rc<0)throw new Exception(Err(h.Handle));any=true;
            int len=Marshal.ReadInt32(hdr,8);if(len<=0||len>65535)continue;var bytes=new byte[len];Marshal.Copy(data,bytes,0,len);observer.Packet(bytes,h.Link);}}
            observer.Flush();if(!any)stop.Token.WaitHandle.WaitOne(12);}
    }catch(Exception ex){if(!stop.IsCancellationRequested)Events.Enqueue(new("error",Message:ex.Message));}finally{foreach(var h in handles)pcap_close(h.Handle);}}
}

internal sealed class ProtocolObserver {
    readonly int port; readonly Action<WireEvent> emit;
    readonly Dictionary<string,Peer> peers=new();
    readonly HashSet<string> locals; readonly string guestHost; readonly Func<string,int,string,int,bool> isBot; readonly Action<HostLobbySignal>? hostSignal;
    Peer? active; DateTime groupDue; readonly List<WireEvent> deferred=new();
    public ProtocolObserver(int port,Action<WireEvent> emit,HashSet<string>? locals=null,string guestHost="",Func<string,int,string,int,bool>? isBot=null,Action<HostLobbySignal>? hostSignal=null){this.hostSignal=hostSignal;this.port=port;this.emit=emit;this.locals=locals??new(){"127.0.0.1","::1"};this.guestHost=guestHost;this.isBot=isBot??((_,_,_,_)=>false);}
    void SendActive(WireEvent e){if(groupDue!=DateTime.MinValue)deferred.Add(e);else emit(e);}
    public void Flush(bool force=false){if(groupDue==DateTime.MinValue||(!force&&DateTime.UtcNow<groupDue))return;groupDue=DateTime.MinValue;if(active!=null)EmitGroup(active);foreach(var e in deferred)emit(e);deferred.Clear();}
    sealed class Direction {
        public bool Syn, Failed; public uint Next; public List<byte> Buffer=new();
        public void Feed(uint seq,bool syn,byte[] payload,Action<byte[]> frame){
            if(syn){if(Syn)return;Syn=true;Failed=false;Next=unchecked(seq+1);Buffer.Clear();seq=Next;}
            if(!Syn||Failed||payload.Length==0)return;
            int delta=unchecked((int)(seq-Next));if(delta>0){Failed=true;Buffer.Clear();return;} // fail closed on a missing segment
            int skip=-delta;if(skip>=payload.Length)return;if(skip<0){Failed=true;return;}
            Buffer.AddRange(payload.AsSpan(skip).ToArray());Next=unchecked(Next+(uint)(payload.Length-skip));
            while(Buffer.Count>=2){int size=Buffer[0]|Buffer[1]<<8;if(size==0){Failed=true;Buffer.Clear();return;}if(Buffer.Count<size+2)break;var f=Buffer.GetRange(2,size).ToArray();Buffer.RemoveRange(0,size+2);frame(f);}
        }
    }
    sealed class Peer {
        public Direction ToServer=new(),FromServer=new(); public bool Create,Host,Started,Closed,Joined,Ready; public int Seat=-1,Hand=5; public bool Single,Relay; public int Team1,Team2,BestOf; public int LocalPlayer=-1; public WireDeck? Deck; public string Name="",Client="",Server=""; public int ClientPort; public bool LocalClient; public Dictionary<int,string> Roster=new(); public DateTime StartUtc;
    }
    static ushort U16(byte[] b,int p)=>BinaryPrimitives.ReadUInt16BigEndian(b.AsSpan(p,2));
    static int I32(byte[] b,int p)=>BinaryPrimitives.ReadInt32LittleEndian(b.AsSpan(p,4));
    public void Packet(byte[] b,int link){
        int ip=link==1?14:4;if(b.Length<ip+20)return;int version=b[ip]>>4;int tcp,end;string family,srcIp,dstIp;
        if(version==4){int ihl=(b[ip]&15)*4;if(ihl<20||b[ip+9]!=6||U16(b,ip+6)%16384!=0)return;
            srcIp=new IPAddress(b.AsSpan(ip+12,4)).ToString();dstIp=new IPAddress(b.AsSpan(ip+16,4)).ToString();
            tcp=ip+ihl;end=ip+U16(b,ip+2);family="4";}
        else if(version==6){if(b.Length<ip+40||b[ip+6]!=6)return;var loop=IPAddress.IPv6Loopback.GetAddressBytes();if(!b.AsSpan(ip+8,16).SequenceEqual(loop)||!b.AsSpan(ip+24,16).SequenceEqual(loop))return;tcp=ip+40;end=tcp+U16(b,ip+4);family="6";srcIp=dstIp="::1";}
        else return;
        if(end>b.Length||tcp+20>end)return;int src=U16(b,tcp),dst=U16(b,tcp+2);bool outgoing=dst==port;if(!outgoing&&src!=port)return;
        int hdr=(b[tcp+12]>>4)*4;if(hdr<20||tcp+hdr>end)return;bool syn=(b[tcp+13]&2)!=0, ack=(b[tcp+13]&16)!=0, fin=(b[tcp+13]&5)!=0;
        string client=outgoing?srcIp:dstIp, server=outgoing?dstIp:srcIp;int clientPort=outgoing?src:dst;
        if(guestHost==""?!locals.Contains(server):server!=guestHost||!locals.Contains(client))return;
        uint seq=BinaryPrimitives.ReadUInt32BigEndian(b.AsSpan(tcp+4,4));string key=family+"|"+client+"|"+clientPort+"|"+server;
        if(outgoing&&syn&&!ack){if(!peers.TryGetValue(key,out var prev)||prev.Closed||!prev.ToServer.Syn)peers[key]=new(){Client=client,Server=server,ClientPort=clientPort,LocalClient=locals.Contains(client)};}
        if(!peers.TryGetValue(key,out var peer))return;
        var payload=b.AsSpan(tcp+hdr,end-tcp-hdr).ToArray();var direction=outgoing?peer.ToServer:peer.FromServer;
        direction.Feed(seq,syn,payload,f=>Frame(peer,outgoing,f));
        if(fin&&!peer.Closed)ClosePeer(peer);
        if(peers.Count>64)foreach(var k in peers.Where(x=>x.Value.Closed).Select(x=>x.Key).ToArray())peers.Remove(k);
    }
    bool IsLocalHost(Peer peer)=>guestHost==""&&peer.LocalClient&&peer.Create&&peer.Joined&&peer.Host&&
        ((peer.Client=="127.0.0.1"&&peer.Server=="127.0.0.1")||(peer.Client=="::1"&&peer.Server=="::1"));
    void HostSignal(Peer peer,string kind){if(IsLocalHost(peer))hostSignal?.Invoke(new(kind,peer.ClientPort,DateTime.UtcNow));}
    void ClosePeer(Peer peer){
        if(peer.Closed)return;peer.Closed=true;HostSignal(peer,"exit");
        if(peer==active&&peer.Started){peer.Started=false;SendActive(new("closed"));Flush(true);}
    }
    internal static void HostExitSelfTest(){
        var signals=new List<HostLobbySignal>();var events=new List<WireEvent>();
        var o=new ProtocolObserver(7911,events.Add,hostSignal:signals.Add);
        var host=new Peer{Client="127.0.0.1",Server="127.0.0.1",ClientPort=45123,LocalClient=true,Create=true,Joined=true,Host=true};
        var bot=new Peer{Client="127.0.0.1",Server="127.0.0.1",ClientPort=45124,LocalClient=true,Joined=true};
        o.ClosePeer(bot);if(signals.Count!=0)throw new Exception("Saída Host: bot não deve fechar o jogo.");
        o.ClosePeer(host);o.ClosePeer(host);
        if(signals.Count!=1||signals[0].Kind!="exit"||signals[0].ClientPort!=45123||events.Count!=0)throw new Exception("Saída Host: cancelamento sem recompensa.");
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
                    peer.Joined=true;peer.Hand=f[17];peer.Team1=I32(f,33);peer.Team2=I32(f,37);peer.BestOf=I32(f,41);peer.Relay=(I32(f,45)&0x80)!=0;peer.Single=peer.Team1==1&&peer.Team2==1&&peer.BestOf==1;
                }break;
            case 0x02: if(f.Length>=2&&f[1]==2){peer.Ready=false;peer.Deck=null;}break; // deck error
            case 0x13: if(f.Length>=2){int seat=f[1]&15;if(peer.Seat>=0&&seat!=peer.Seat){peer.Ready=false;peer.Deck=null;}peer.Seat=seat;peer.Host=(f[1]>>4)!=0;}break;
            case 0x20: if(f.Length>=42&&f[41]<6)peer.Roster[f[41]]=Encoding.Unicode.GetString(f,1,40).TrimEnd('\0');break;
            case 0x21: if(f.Length>=2){int old=f[1]>>4,change=f[1]&15;if(change<6){if(peer.Roster.Remove(old,out var name))peer.Roster[change]=name;}else if(change==8||change==11)peer.Roster.Remove(old);if(old==peer.Seat&&(change==10||change==8||change==11)){peer.Ready=false;}}break;
            case 0x15: // actual server-confirmed start
                bool guest=guestHost!="";
                if((guest?(!peer.LocalClient||peer.Create||peer.Host):(!peer.Create||!peer.Host||!peer.LocalClient))||peer.Started)break;
                Flush(true);if(active!=null&&active.Started&&active!=peer){active.Started=false;emit(new("closed"));}
                active=peer;peer.Started=true;peer.LocalPlayer=-1;peer.StartUtc=DateTime.UtcNow;HostSignal(peer,"start");
                if(!peer.Single||guest){groupDue=DateTime.UtcNow.AddMilliseconds(500);break;}
                var rivals=peers.Values.Where(x=>x!=peer&&!x.Closed&&x.Joined&&x.Seat==1-peer.Seat&&!x.Host&&!x.ToServer.Failed&&!x.FromServer.Failed).ToArray();
                string reason=!peer.Joined||peer.Seat<0||peer.Seat>1?"Sala 1x1 não identificada.":peer.ToServer.Failed||peer.FromServer.Failed?"Fluxo incompleto.":rivals.Length!=1?"Não foi possível identificar um único adversário.":peer.Deck==null||rivals[0].Deck==null||!peer.Ready||!rivals[0].Ready?"Deck enviado à sala não capturado.":"";
                emit(new("start",new(peer.Deck,rivals.Length==1?rivals[0].Deck:null,rivals.Length==1?rivals[0].Name:"",peer.Hand,reason)));break;
            case 0x01: // STOC_GAME_MSG; MSG_START and MSG_WIN, winner is relative to engine turn order
                if(peer!=active||!peer.Started||f.Length<3)break;
                if(f[1]==4&&(f[2]&0xf0)==0&&(f[2]&15)<=1)peer.LocalPlayer=f[2]&15;
                if(f[1]==5&&f[2]<=2){
                    if(peer.LocalPlayer>=0&&!peer.ToServer.Failed&&!peer.FromServer.Failed)SendActive(new("outcome",Message:f[2]==2?"DRAW":f[2]==peer.LocalPlayer?"WIN":"LOSS"));
                    peer.Started=false;SendActive(new("closed"));Flush(true);
                }break;
            case 0x16: if(peer==active&&peer.Started){peer.Started=false;SendActive(new("closed"));Flush(true);}break;
        }
    }
    void EmitGroup(Peer peer){
        bool guest=guestHost!="";int total=peer.Team1+peer.Team2;
        string reason=!peer.Joined||peer.BestOf!=1||peer.Relay||!GroupRules.ValidSize(peer.Team1,peer.Team2)||peer.Seat<0||peer.Seat>=total?"Grupo exige Tag/Best of 1, sem Relay, 1–3 por equipe e ao menos 3 duelistas.":peer.ToServer.Failed||peer.FromServer.Failed||!peer.Ready||peer.Deck==null?"Fluxo ou deck próprio incompleto.":"";
        var members=new List<GroupMember>();
        var roster=Enumerable.Range(0,Math.Clamp(total,0,6)).Select(i=>peer.Roster.GetValueOrDefault(i,"")).ToArray();
        if(reason==""&&(roster.Any(string.IsNullOrWhiteSpace)||roster[peer.Seat]!=peer.Name))reason="Lista de participantes incompleta; crie a sala após ativar o monitor.";
        if(reason==""&&!guest){
            var seats=peers.Values.Where(x=>!x.Closed&&x.Joined&&x.Seat>=0&&x.Seat<total&&x.Team1==peer.Team1&&x.Team2==peer.Team2&&x.BestOf==1&&!x.Relay).ToArray();
            if(seats.Length!=total||seats.Select(x=>x.Seat).Distinct().Count()!=total||seats.Any(x=>x.Deck==null||!x.Ready||x.ToServer.Failed||x.FromServer.Failed||roster[x.Seat]!=x.Name))reason="Nem todos os decks/assentos foram capturados. Confira Npcap e o adaptador LAN.";
            else{foreach(var x in seats.OrderBy(x=>x.Seat)){bool bot=x!=peer&&x.LocalClient&&isBot(x.Client,x.ClientPort,x.Server,port);members.Add(new(){Seat=x.Seat,Name=x.Name,Bot=bot,MainExtra=x.Deck!.MainExtra,Side=x.Deck.Side});}
                reason=GroupRules.CheckTeams(peer.Team1,peer.Team2,peer.Seat,members);}
        }
        var group=new WireGroup(guest,peer.Team1,peer.Team2,peer.Seat,peer.Name,roster,members.ToArray(),peer.StartUtc);
        emit(new("start",new(peer.Deck,null,"",peer.Hand,reason,group)));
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

    // Synthetic host and guest streams, using the same Frame parser and delayed group start.
    internal static void GroupSelfTest(){
        void Check(bool ok,string name){if(!ok)throw new InvalidOperationException("Autoteste protocolo grupo: "+name);}
        void Run(int a,int b,int hostSeat,bool guest,bool missing,bool win){
            var events=new List<WireEvent>();var obs=new ProtocolObserver(7911,events.Add,new(){"127.0.0.1","10.0.0.8"},guest?"10.0.0.7":"",(_,cp,_,_)=>cp>=46000);
            int total=a+b,localSeat=guest?(hostSeat==0?1:hostSeat-1):hostSeat;int hostTeam=GroupRules.Team(hostSeat,a);
            byte[] Join(){var f=new byte[49];f[0]=0x12;f[17]=5;BinaryPrimitives.WriteUInt32LittleEndian(f.AsSpan(25),4043399681u);BinaryPrimitives.WriteInt32LittleEndian(f.AsSpan(33),a);BinaryPrimitives.WriteInt32LittleEndian(f.AsSpan(37),b);BinaryPrimitives.WriteInt32LittleEndian(f.AsSpan(41),1);return f;}
            byte[] Name(byte op,int seat){var f=new byte[op==0x20?42:41];f[0]=op;Encoding.Unicode.GetBytes("P"+seat).CopyTo(f,1);if(op==0x20)f[41]=(byte)seat;return f;}
            byte[] Deck(int seat){var f=new byte[9+4*20];f[0]=2;BinaryPrimitives.WriteInt32LittleEndian(f.AsSpan(1),20);for(int i=0;i<20;i++)BinaryPrimitives.WriteInt32LittleEndian(f.AsSpan(9+4*i),1000+seat*100+i);return f;}
            Peer? local=null;
            for(int i=0;i<total;i++){
                if(guest&&i!=localSeat)continue;
                bool bot=GroupRules.Team(i,a)!=hostTeam;bool owner=i==hostSeat;
                var p=new Peer{LocalClient=bot||owner||guest,ClientPort=bot?46000+i:45000+i,Client=bot||owner?"127.0.0.1":"10.0.0.8",Server=guest?"10.0.0.7":"127.0.0.1"};obs.peers[i.ToString()]=p;
                obs.Frame(p,true,Name(0x10,i));obs.Frame(p,true,new byte[]{owner&&!guest?(byte)0x11:(byte)0x12});obs.Frame(p,false,Join());obs.Frame(p,false,new byte[]{0x13,(byte)(i|(owner&&!guest?0x10:0))});
                if(!missing||i!=total-1)obs.Frame(p,true,Deck(i));obs.Frame(p,true,new byte[]{0x22});
                for(int j=0;j<total;j++)obs.Frame(p,false,Name(0x20,j));if(i==localSeat)local=p;
            }
            Check(local!=null,"participante local");obs.Frame(local!,false,new byte[]{0x15});obs.Flush(true);
            Check(events.Count==1&&events[0].Start?.Group!=null,"início em grupo");var start=events[0].Start!;
            Check((start.Error=="")==!missing,"deck ausente rejeitado");if(!missing){Check(start.Group!.Guest==guest&&start.Group.Members.Length==(guest?0:total),"participantes");}
            // Engine team 1 is represented by player 0 or 1 depending on which side starts.
            obs.Frame(local!,false,new byte[]{1,4,1});obs.Frame(local!,false,new byte[]{1,5,(byte)(win?1:0)});obs.Frame(local!,false,new byte[]{1,5,(byte)(win?1:0)});
            Check(events.Count==3&&events[1].Message==(win?"WIN":"LOSS")&&events[2].Kind=="closed","resultado único");
        }
        Run(1,2,0,false,false,true);Run(2,1,0,false,false,true);Run(2,2,0,false,false,true);Run(3,3,3,false,false,false);Run(2,2,0,false,true,true);Run(2,2,0,true,false,true);
    }

}
