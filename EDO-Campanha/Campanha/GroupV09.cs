using System.Buffers.Binary;
using System.Diagnostics;
using System.Drawing;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Windows.Forms;

// Only the host can classify an opponent as a local WindBot process. A nickname is not proof.
internal static class GroupTcp {
    [DllImport("iphlpapi.dll")] static extern uint GetExtendedTcpTable(IntPtr table,ref int size,bool order,int family,int tableClass,uint reserved);
    internal static bool IsWindBot(string client,int clientPort,string server,int serverPort){
        try{var local=IPAddress.Parse(client);var remote=IPAddress.Parse(server);if(local.AddressFamily!=remote.AddressFamily)return false;
            bool v6=local.AddressFamily==AddressFamily.InterNetworkV6;int size=0;int af=v6?23:2;
            GetExtendedTcpTable(IntPtr.Zero,ref size,false,af,5,0);if(size<4||size>16_000_000)return false;
            for(int attempt=0;attempt<2;attempt++){if(size<4||size>16_000_000)return false;var p=Marshal.AllocHGlobal(size);try{uint rc=GetExtendedTcpTable(p,ref size,false,af,5,0);if(rc==122)continue;if(rc!=0)return false;
                int n=Marshal.ReadInt32(p),stride=v6?56:24;if(n<0||4L+(long)n*stride>size)return false;
                int Port(IntPtr q,int off)=>((int)Marshal.ReadByte(q,off)<<8)|Marshal.ReadByte(q,off+1);
                bool Address(IntPtr q,int off,IPAddress target){byte[] data=target.GetAddressBytes();var bytes=new byte[data.Length];Marshal.Copy(IntPtr.Add(q,off),bytes,0,bytes.Length);return bytes.SequenceEqual(data);}
                for(int i=0;i<n;i++){IntPtr q=IntPtr.Add(p,4+i*stride);int lp=v6?20:8,rp=v6?44:16,la=v6?0:4,ra=v6?24:12;
                    if(Port(q,lp)!=clientPort||Port(q,rp)!=serverPort||!Address(q,la,local)||!Address(q,ra,remote))continue;
                    int pid=Marshal.ReadInt32(q,v6?52:20);using var process=Process.GetProcessById(pid);
                    return process.ProcessName.Equals("WindBot",StringComparison.OrdinalIgnoreCase)&&Path.GetFileName(process.MainModule?.FileName??"").Equals("WindBot.exe",StringComparison.OrdinalIgnoreCase);
                }return false;
            }finally{Marshal.FreeHGlobal(p);}}return false;
        }catch{return false;}
    }
}
public sealed class GroupMember {
    public int Seat {get;set;} public string Name {get;set;}="";public bool Bot {get;set;}
    public int[] MainExtra {get;set;}=Array.Empty<int>();public int[] Side {get;set;}=Array.Empty<int>();
}
internal sealed record WireGroup(bool Guest,int Team1,int Team2,int Seat,string Name,string[] Roster,GroupMember[] Members,DateTime StartedUtc);
public sealed class GroupReceipt {
    public int Version {get;set;}=1;public string Id {get;set;}="";public string Cutoff {get;set;}="";
    public int Team1 {get;set;} public int Team2 {get;set;} public int HostSeat {get;set;} public string Outcome {get;set;}="";
    public DateTime StartedUtc {get;set;} public DateTime FinishedUtc {get;set;} public GroupMember[] Members {get;set;}=Array.Empty<GroupMember>();
}
public sealed class GroupGuestEvidence {
    public string Id {get;set;}="";public string Cutoff {get;set;}="";public int Team1 {get;set;} public int Team2 {get;set;} public int Seat {get;set;}
    public string Name {get;set;}="";public string[] Roster {get;set;}=Array.Empty<string>();public string DeckHash {get;set;}="";public string Outcome {get;set;}="";
    public DateTime StartedUtc {get;set;} public DateTime FinishedUtc {get;set;}
}
internal static class GroupRules {
    internal static bool ValidSize(int a,int b)=>a>=1&&a<=3&&b>=1&&b<=3&&a+b>=3;
    internal static int Team(int seat,int a)=>seat<a?0:1;
    internal static bool ValidOutcome(string? s)=>s is "WIN" or "LOSS" or "DRAW";
    internal static string CheckTeams(int a,int b,int hostSeat,IReadOnlyList<GroupMember> members){
        if(!ValidSize(a,b)||hostSeat<0||hostSeat>=a+b||members.Count!=a+b)return "Tamanho de grupo inválido.";
        if(members.Any(x=>x==null||x.Seat<0||x.Seat>=a+b||string.IsNullOrWhiteSpace(x.Name)||x.Name.Length>20||x.MainExtra==null||x.Side==null||x.MainExtra.Length<20||x.MainExtra.Length>75||x.Side.Length>15||x.MainExtra.Concat(x.Side).Any(id=>id<=0))||members.Select(x=>x.Seat).Distinct().Count()!=a+b)return "Assentos ou decks incompletos.";
        int team=Team(hostSeat,a);if(members.Any(x=>x.Bot==(Team(x.Seat,a)==team)))return "Equipe humana contra equipe de WindBots locais obrigatória (sem PvP ou bots aliados).";
        return "";
    }
    internal static string Hash(IEnumerable<int> mainExtra,IEnumerable<int> side)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join(",",mainExtra.OrderBy(x=>x))+"|"+string.Join(",",side.OrderBy(x=>x)))));
    internal static string CheckReceipt(GroupReceipt r){
        if(r.Version!=1||!Guid.TryParseExact(r.Id,"N",out _)||!ValidOutcome(r.Outcome)||r.Members==null||r.StartedUtc.Kind!=DateTimeKind.Utc||r.FinishedUtc.Kind!=DateTimeKind.Utc||r.FinishedUtc<r.StartedUtc||r.FinishedUtc-r.StartedUtc>TimeSpan.FromHours(12))return "Comprovante de grupo inválido.";
        return CheckTeams(r.Team1,r.Team2,r.HostSeat,r.Members);
    }
    internal static bool Matches(GroupGuestEvidence e,GroupReceipt r){
        if(e.Team1!=r.Team1||e.Team2!=r.Team2||e.Seat==r.HostSeat||e.Seat<0||e.Seat>=r.Team1+r.Team2||Team(e.Seat,r.Team1)!=Team(r.HostSeat,r.Team1)||e.Outcome!=r.Outcome||!ValidOutcome(e.Outcome))return false;
        if(Math.Abs((e.StartedUtc-r.StartedUtc).TotalSeconds)>120||Math.Abs((e.FinishedUtc-r.FinishedUtc).TotalSeconds)>120)return false;
        var seats=r.Members.OrderBy(x=>x.Seat).ToArray();var member=seats[e.Seat];
        return e.Roster.SequenceEqual(seats.Select(x=>x.Name))&&!member.Bot&&member.Name==e.Name&&Hash(member.MainExtra,member.Side)==e.DeckHash;
    }
    internal static void SelfTest(){
        void Check(bool ok,string name){if(!ok)throw new Exception("Teste grupo: "+name);}
        GroupMember Member(int seat,bool bot)=>new(){Seat=seat,Bot=bot,Name="P"+seat,MainExtra=Enumerable.Range(100+seat*100,20).ToArray()};
        foreach(var (a,b) in new[]{(1,2),(2,1),(2,2),(3,3),(1,3),(3,1)}){var ms=Enumerable.Range(0,a+b).Select(i=>Member(i,i>=a)).ToArray();Check(CheckTeams(a,b,0,ms)=="",$"{a}x{b}");Check(CheckTeams(b,a,b,Enumerable.Range(0,a+b).Select(i=>Member(i,i<b)).ToArray())=="","host equipe 2");ms[^1].Bot=false;Check(CheckTeams(a,b,0,ms)!="","PvP rejeitado");}
        var now=DateTime.UtcNow;var r=new GroupReceipt{Id=Guid.NewGuid().ToString("N"),Team1=2,Team2=2,HostSeat=0,Outcome="WIN",StartedUtc=now,FinishedUtc=now.AddMinutes(3),Members=new[]{Member(0,false),Member(1,false),Member(2,true),Member(3,true)}};
        var e=new GroupGuestEvidence{Team1=2,Team2=2,Seat=1,Name="P1",Outcome="WIN",StartedUtc=now,FinishedUtc=r.FinishedUtc,Roster=r.Members.Select(x=>x.Name).ToArray(),DeckHash=Hash(r.Members[1].MainExtra,r.Members[1].Side)};
        Check(CheckReceipt(r)==""&&Matches(e,r),"comprovante 2x2");e.Outcome="LOSS";Check(!Matches(e,r),"resultado divergente");e.Outcome="WIN";e.DeckHash="alterado";Check(!Matches(e,r),"deck divergente");Check(!ValidSize(1,1)&&!ValidSize(4,1),"formatos rejeitados");
    }
}
public partial class Campaign {
    readonly Button groupNetwork=new(){Text="Rede / equipe",AutoSize=true};
    readonly Button groupClaim=new(){Text="Resgatar grupo",AutoSize=true};
    WireGroup? activeGroup; WireDeck? activeGroupDeck;
    string GroupFolder=>Path.Combine(Home,"duelos-grupo");
    string MonitorConfig=>Path.Combine(ShopRoot,"monitor.json");
    static string NormalizeGuest(string text){if(string.IsNullOrWhiteSpace(text))return "";if(!IPAddress.TryParse(text.Trim(),out var addr)||addr.AddressFamily!=AddressFamily.InterNetwork||IPAddress.IsLoopback(addr)||addr.Equals(IPAddress.Any)||addr.GetAddressBytes()[0]>=224)throw new Exception("Informe o IPv4 LAN/ZeroTier do anfitrião (sem porta).");return addr.ToString();}
    string GuestHost(){if(!File.Exists(MonitorConfig))return "";using var d=JsonDocument.Parse(File.ReadAllText(MonitorConfig));return d.RootElement.TryGetProperty("HostIPv4",out var p)?NormalizeGuest(p.GetString()??""):"";}
    void GroupSettings(){if(loading||editorSession||quickActiveV015||state.Pending!="")throw new Exception("Finalize o duelo antes de configurar a rede.");
        using var w=new Form{Text="Duelos em grupo • rede",Size=new Size(530,365),StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false};
        var panel=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,WrapContents=false,Padding=new Padding(14)};
        var ip=new TextBox{Width=440,Text=GuestHost(),PlaceholderText="Vazio = anfitrião"};var info=new Label{AutoSize=true,MaximumSize=new Size(460,0),Text="Anfitrião: deixe vazio. Convidado: informe o IPv4 LAN/ZeroTier do anfitrião. Use a porta da sala (geralmente 7911). Abra a campanha antes de criar/entrar na sala. Use somente rede privada de confiança."};
        var portBox=new NumericUpDown{Minimum=1,Maximum=65535,Value=MonitorPort(),Width=120};var apply=new Button{Text="Aplicar e reativar monitor",AutoSize=true};var receipts=new Button{Text="Abrir comprovantes do anfitrião",AutoSize=true};
        panel.Controls.AddRange(new Control[]{info,ip,new Label{Text="Porta EDOPro (igual em ambos os PCs)",AutoSize=true},portBox,apply,receipts,new Label{AutoSize=true,Text=$"Duelos de convidado aguardando comprovante: {state.GroupGuestEvidence.Count}"}});w.Controls.Add(panel);
        apply.Click+=(_,_)=>{try{if(loading||state.Pending!="")throw new Exception("Um duelo foi iniciado; finalize antes de mudar a rede.");string addr=NormalizeGuest(ip.Text);var cfg=File.Exists(MonitorConfig)?JsonNode.Parse(File.ReadAllText(MonitorConfig))?.AsObject()??new JsonObject():new JsonObject();cfg["HostIPv4"]=addr;cfg["Port"]=(int)portBox.Value;string tmp=MonitorConfig+".tmp";File.WriteAllText(tmp,cfg.ToJsonString(json));File.Move(tmp,MonitorConfig,true);StartMonitor();w.Close();}catch(Exception ex){MessageBox.Show(w,ex.Message);}};
        receipts.Click+=(_,_)=>{Directory.CreateDirectory(GroupFolder);Process.Start(new ProcessStartInfo(GroupFolder){UseShellExecute=true});};EDOTheme.Dialog(w);w.ShowDialog(this);
    }
    string ValidateGroupDeck(GroupMember member,DateTime at){var wire=new WireDeck(member.MainExtra,member.Side);string reason=ValidateWire(wire,false,out _,out _);if(reason!="")return reason;
        foreach(int id in wire.MainExtra.Concat(wire.Side)){var card=EligibleCard(id)!;var d=Legendary(card.Id);if(d!=null?!LegendaryRules.Unlocked(d,at):!ValidDate(card.FirstTcg,out var date)||date>at)return "Fora da sua época no início do duelo: "+card.Name;}return "";
    }
    void BeginGroup(WireStart start){var g=start.Group!;activeGroup=g;activeGroupDeck=start.Player;
        string reason=start.Error;string self=ValidateWire(start.Player,true,out int main,out int extra);state.Main=main;state.Extra=extra;
        if(reason==""&&self!="")reason="Seu deck: "+self;
        if(reason==""&&!g.Guest){reason=GroupRules.CheckTeams(g.Team1,g.Team2,g.Seat,g.Members);if(reason=="")foreach(var m in g.Members){var err=ValidateGroupDeck(m,Cutoff);if(err!=""){reason=m.Name+": "+err;break;}}}
        state.AutoReason=reason;state.AutoVerified=reason=="";
        string msg=reason!=""?"GRUPO SEM PRÊMIO • "+reason:g.Guest?$"GRUPO {g.Team1}x{g.Team2} • seu deck validado; aguarde resultado e comprovante.":$"GRUPO VÁLIDO {g.Team1}x{g.Team2} • {g.Members.Count(x=>x.Bot)} WindBot(s) • decks capturados.";
        Log(msg);Save();RefreshUi();status.Text=msg;monitorStatus.Text=msg;
    }
    void ApplyGroupOutcome(string outcome){ReadEconomy();if(outcome=="WIN"){int value=economy.GroupWin??economy.DefaultWin;state.Coins=checked(state.Coins+value);state.Wins=checked(state.Wins+1);status.Text=$"VITÓRIA EM GRUPO! +{value} moedas.";}else if(outcome=="LOSS"){state.Losses=checked(state.Losses+1);status.Text="Derrota em grupo. Sem moedas.";}else status.Text="Empate em grupo. Sem moedas.";}
    void FinishGroup(){var g=activeGroup;if(g==null||state.Pending==""||!GroupRules.ValidOutcome(state.AutoOutcome))return;string outcome=state.AutoOutcome;
        if(!state.AutoVerified){string reason=state.AutoReason;Log("Grupo sem prêmio: "+reason);ClearPending();status.Text="Grupo sem prêmio: "+reason;return;}
        var finish=DateTime.UtcNow;if(finish-g.StartedUtc>TimeSpan.FromHours(12)||finish<g.StartedUtc){Log("Grupo fora do intervalo de validação.");ClearPending();return;}
        if(g.Guest){if(activeGroupDeck==null)throw new Exception("Deck do convidado não capturado.");
            state.GroupGuestEvidence.Add(new(){Id=state.Pending,Cutoff=state.Cutoff,Team1=g.Team1,Team2=g.Team2,Seat=g.Seat,Name=g.Name,Roster=g.Roster,DeckHash=GroupRules.Hash(activeGroupDeck.MainExtra,activeGroupDeck.Side),Outcome=outcome,StartedUtc=g.StartedUtc,FinishedUtc=finish});
            Log("Grupo capturado: "+outcome+". Aguarde comprovante do anfitrião.");ClearPending();status.Text="DUELO EM GRUPO CAPTURADO • use Resgatar grupo com o arquivo do anfitrião.";return;}
        var r=new GroupReceipt{Id=state.Pending,Cutoff=state.Cutoff,Team1=g.Team1,Team2=g.Team2,HostSeat=g.Seat,Outcome=outcome,StartedUtc=g.StartedUtc,FinishedUtc=finish,Members=g.Members};string check=GroupRules.CheckReceipt(r);if(check!="")throw new Exception(check);
        Directory.CreateDirectory(GroupFolder);string path=Path.Combine(GroupFolder,r.Id+".grupo.json");if(!File.Exists(path)){File.WriteAllText(path+".tmp",JsonSerializer.Serialize(r,json));File.Move(path+".tmp",path,true);}
        ApplyGroupOutcome(outcome);state.GroupReceiptIds.Add(r.Id);string msg=status.Text;Log(msg+$" • {g.Team1}x{g.Team2} • comprovante {r.Id}");ClearPending();status.Text=msg+" Comprovante em Rede / equipe.";
    }
    void ImportGroup(){if(loading||state.Pending!=""||!state.Starter||pool.Count==0)throw new Exception("Finalize o duelo/carregamento antes de resgatar.");if(state.GroupGuestEvidence.Count==0)throw new Exception("Nenhum duelo em grupo capturado neste PC aguardando comprovante.");
        using var f=new OpenFileDialog{Title="Comprovante do anfitrião",Filter="Comprovante de grupo (*.grupo.json)|*.grupo.json",CheckFileExists=true};if(f.ShowDialog(this)!=DialogResult.OK)return;
        if(loading||state.Pending!="")throw new Exception("Um duelo foi iniciado. Finalize antes de resgatar.");if(new FileInfo(f.FileName).Length>128_000)throw new Exception("Comprovante excede o tamanho permitido.");var r=JsonSerializer.Deserialize<GroupReceipt>(File.ReadAllText(f.FileName))??throw new Exception("Comprovante inválido.");string check=GroupRules.CheckReceipt(r);if(check!="")throw new Exception(check);
        if(state.GroupReceiptIds.Contains(r.Id))throw new Exception("Comprovante já resgatado neste save.");var matches=state.GroupGuestEvidence.Where(e=>GroupRules.Matches(e,r)).ToArray();if(matches.Length!=1)throw new Exception(matches.Length==0?"Nenhum duelo local coincide com o comprovante (participantes, deck, resultado e horário).":"Comprovante ambíguo: mais de um duelo coincide. Nenhuma moeda foi dada.");
        var evidence=matches[0];if(!ValidDate(evidence.Cutoff,out var at)||!ValidDate(r.Cutoff,out _))throw new Exception("Época do comprovante inválida.");ScanLegendary();foreach(var m in r.Members){var err=ValidateGroupDeck(m,at);if(err!="")throw new Exception(m.Name+": "+err);}
        ApplyGroupOutcome(evidence.Outcome);string msg=status.Text;state.GroupReceiptIds.Add(r.Id);state.GroupGuestEvidence.Remove(evidence);Log(msg+$" • comprovante do anfitrião {r.Id}");Save();RefreshUi();status.Text=msg;
    }
}
