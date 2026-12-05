#!/usr/bin/env python3
"""Adapta o código-fonte da Campanha (Windows Forms) para rodar no Linux pelo Wine.

Uso: python3 adaptar_campanha.py <pasta Campanha de origem> <pasta de destino>

A pasta de origem (a que vem da main/do .rar) NUNCA é alterada: os arquivos são
copiados para o destino e só a cópia recebe as mudanças. Assim, uma versão nova da
main pode ser colocada no lugar e adaptada de novo sem conflito.

Mudanças aplicadas:
  1. Program.cs: encontra e abre o executável Linux "EDOPro" (sem .exe).
  2. LocalDuelMonitor.cs: sem Npcap, lê a captura .pcap feita pelo tcpdump (EDOCAMP_PCAP).
     GroupV09.cs (v0.9+): reconhece os WindBots do Linux pela lista EDOCAMP_WINDBOTS.
  3. Motor (Quick Duel / Editar decks, v0.1.5+): no Wine o Process.Start de um binário Linux
     não devolve processo; o EDOPro-campanha nativo é iniciado pela "ponte" de
     linux/campanha/LinuxHost.cs (Campanha.exe --linux-bridge), que espera o motor terminar.
     Process.GetProcessesByName também passa a ver processos Linux (lista EDOCAMP_PROCS).
  4. Campanha.csproj: inclui o SQLite (e_sqlite3) para substituir o winsqlite3.dll
     do Windows 10/11, que o Wine não tem (usado pela forja Legendary, v0.7+).

Se algum trecho esperado não for encontrado (o código mudou demais), o script para
com uma mensagem dizendo qual adaptação precisa ser revista.
"""
import shutil
import sys
from pathlib import Path

IGNORAR = shutil.ignore_patterns("bin", "obj", "out", "out-*")

MONITOR_LINUX = r'''    // [linux] Sem Npcap (Wine): o 2_ABRIR_CAMPANHA.sh roda o tcpdump no Linux (todas as
    // interfaces: loopback + LAN/ZeroTier) gravando um .pcap e passa o caminho em EDOCAMP_PCAP;
    // aqui lemos esse arquivo enquanto ele cresce.
    void Run(){string? pcapFile=Environment.GetEnvironmentVariable("EDOCAMP_PCAP");
        if(!string.IsNullOrEmpty(pcapFile)){RunFromFile(pcapFile);return;}
        RunNpcap();}
    void RunFromFile(string path){try{
        long startSec=DateTimeOffset.UtcNow.ToUnixTimeSeconds()-1; // ignora pacotes antigos do arquivo
        var ports=(Environment.GetEnvironmentVariable("EDOCAMP_PORTS")??"").Split(' ',StringSplitOptions.RemoveEmptyEntries);
        if(ports.Length>0&&!ports.Contains(Port.ToString()))throw new Exception($"A porta {Port} não está sendo capturada. Feche a campanha e abra de novo pelo 2_ABRIR_CAMPANHA.sh.");
        if(!File.Exists(path))throw new Exception("Captura tcpdump não encontrada. Abra a campanha pelo 2_ABRIR_CAMPANHA.sh.");
        var locals=new HashSet<string>{"127.0.0.1","::1"};
        try{foreach(var n in NetworkInterface.GetAllNetworkInterfaces().Where(n=>n.OperationalStatus==OperationalStatus.Up))foreach(var a in n.GetIPProperties().UnicastAddresses)if(a.Address.AddressFamily==System.Net.Sockets.AddressFamily.InterNetwork)locals.Add(a.Address.ToString());}catch{}
        foreach(var s in (Environment.GetEnvironmentVariable("EDOCAMP_LOCAL_IPS")??"").Split(' ',StringSplitOptions.RemoveEmptyEntries))if(IPAddress.TryParse(s,out var a)&&a.AddressFamily==System.Net.Sockets.AddressFamily.InterNetwork)locals.Add(a.ToString());
        int lan=locals.Count(x=>x!="::1"&&!x.StartsWith("127."));
        if(guestHost!=""&&lan==0)throw new Exception("Nenhum endereço IPv4 de LAN/ZeroTier neste PC. Confira a rede.");
        using var fs=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete);
        var head=new byte[24]; if(!ReadExactly(fs,head,null))return;
        uint magic=BinaryPrimitives.ReadUInt32LittleEndian(head);
        if(magic!=0xa1b2c3d4&&magic!=0xa1b23c4d)throw new Exception("Arquivo de captura inválido.");
        int link=(int)BinaryPrimitives.ReadUInt32LittleEndian(head.AsSpan(20));
        if(link!=0&&link!=1&&link!=108&&link!=113&&link!=276)throw new Exception("Formato de captura não suportado: "+link);
        var observer=new ProtocolObserver(Port,e=>Events.Enqueue(e),locals,guestHost,GroupTcp.IsWindBot,signal=>{HostSignals.Enqueue(signal);while(HostSignals.Count>64)HostSignals.TryDequeue(out _);});
        Events.Enqueue(new("ready",Message:guestHost==""?$"Monitor anfitrião (tcpdump) • porta {Port} • {lan} endereço(s) LAN.":$"Monitor convidado (tcpdump) • {guestHost}:{Port} • {lan} endereço(s) LAN."));
        var rec=new byte[16];
        while(!stop.IsCancellationRequested){
            if(!ReadExactly(fs,rec,observer))return;
            long sec=BinaryPrimitives.ReadUInt32LittleEndian(rec); int len=(int)BinaryPrimitives.ReadUInt32LittleEndian(rec.AsSpan(8));
            if(len<0||len>262144)throw new Exception("Captura corrompida.");
            var bytes=new byte[len]; if(!ReadExactly(fs,bytes,observer))return;
            if(sec<startSec)continue;
            int l=link;
            if(link==113||link==276){ // "Linux cooked" (tcpdump -i any): vira um cabeçalho Ethernet
                int h=link==113?16:20;if(len<h)continue;int proto=link==113?(bytes[14]<<8|bytes[15]):(bytes[0]<<8|bytes[1]);
                if(proto!=0x0800&&proto!=0x86DD)continue;
                var eth=new byte[14+len-h];eth[12]=(byte)(proto>>8);eth[13]=(byte)proto;Array.Copy(bytes,h,eth,14,len-h);bytes=eth;l=1;}
            if(bytes.Length<=65535)observer.Packet(bytes,l);
            observer.Flush();}
    }catch(Exception ex){if(!stop.IsCancellationRequested)Events.Enqueue(new("error",Message:ex.Message));}}
    // Lê n bytes, esperando o tcpdump escrever mais quando chega ao fim do arquivo.
    bool ReadExactly(FileStream fs,byte[] buf,ProtocolObserver? observer){int got=0;while(got<buf.Length){if(stop.IsCancellationRequested)return false;
        int n=fs.Read(buf,got,buf.Length-got);if(n==0){observer?.Flush();Thread.Sleep(20);continue;}got+=n;}return true;}
    void RunNpcap(){var handles=new List<(IntPtr Handle,int Link)>();try{'''

WINDBOT_LINUX = r'''    // [linux] O WindBot roda no Linux (mono WindBot.exe), fora do Wine: a tabela TCP do Windows
    // não o enxerga. O 2_ABRIR_CAMPANHA.sh grava a cada segundo as conexões abertas por processos
    // WindBot.exe (via ss) no arquivo indicado em EDOCAMP_WINDBOTS.
    static bool IsWindBotLinux(string path,string client,int clientPort,string server,int serverPort){try{
        var fi=new FileInfo(path);if(!fi.Exists||DateTime.UtcNow-fi.LastWriteTimeUtc>TimeSpan.FromSeconds(5))return false;
        static string Norm(string s)=>s.Replace("[","").Replace("]","").Replace("::ffff:","").Trim();
        string want=Norm(client)+":"+clientPort+" "+Norm(server)+":"+serverPort;
        return File.ReadAllLines(path).Any(l=>Norm(l)==want);}catch{return false;}}
    internal static bool IsWindBot(string client,int clientPort,string server,int serverPort){
        if(Environment.GetEnvironmentVariable("EDOCAMP_WINDBOTS") is {Length:>0} lista)return IsWindBotLinux(lista,client,clientPort,server,serverPort);
'''

SQLITE_REF = ('<ItemGroup><!-- [linux] substitui winsqlite3.dll no Wine -->'
              '<PackageReference Include="SQLitePCLRaw.lib.e_sqlite3" Version="3.53.3" /></ItemGroup></Project>')

# (arquivo, trecho original, trecho adaptado, descrição)
PATCHES = [
    ("Program.cs",
     'new[]{"EDOPro.exe","ygoprodll.exe","ygopro.exe"}',
     'new[]{"EDOPro.exe","ygoprodll.exe","ygopro.exe","EDOPro"}',
     "procurar o executável Linux EDOPro"),
    ("Program.cs",
     'new System.Diagnostics.ProcessStartInfo(exe){WorkingDirectory=state.Edo,UseShellExecute=true}',
     'new System.Diagnostics.ProcessStartInfo(exe){WorkingDirectory=state.Edo,'
     'UseShellExecute=exe.EndsWith(".exe",StringComparison.OrdinalIgnoreCase)}',
     "abrir o EDOPro Linux pelo Wine"),
    ("LocalDuelMonitor.cs",
     "    void Run(){var handles=new List<(IntPtr Handle,int Link)>();try{",
     MONITOR_LINUX,
     "monitor de duelos via tcpdump (local e LAN/ZeroTier)"),
    ("GroupV09.cs",
     "    internal static bool IsWindBot(string client,int clientPort,string server,int serverPort){\n",
     WINDBOT_LINUX,
     "reconhecer WindBots rodando no Linux (duelos em grupo)"),
    ("Program.cs",
     "[STAThread] static void Main(string[] args) {",
     "[STAThread] static void Main(string[] args) {if(LinuxHost.RunBridge(args))return; /* [linux] ponte do motor */",
     "ponte para o motor Linux (--linux-bridge)"),
    ("MotorEdoPro.cs",
     "var psi = new ProcessStartInfo(exe) { WorkingDirectory = state.Edo, UseShellExecute = false };",
     "var psi = LinuxHost.Start(exe, state.Edo); /* [linux] motor nativo pela ponte */",
     "iniciar o EDOPro-campanha Linux pela ponte"),
    ("Campanha.csproj",
     "</Project>",
     SQLITE_REF,
     "SQLite para a forja Legendary"),
]


def main() -> int:
    if len(sys.argv) != 3:
        print(__doc__)
        return 2
    src, dst = Path(sys.argv[1]).resolve(), Path(sys.argv[2]).resolve()
    if not (src / "Campanha.csproj").is_file():
        print(f"ERRO: {src} não parece a pasta Campanha (falta Campanha.csproj).")
        return 1
    if dst.exists():
        shutil.rmtree(dst)
    shutil.copytree(src, dst, ignore=IGNORAR)
    if not (dst / "MotorEdoPro.cs").is_file():
        print("ERRO: integração do motor ausente (MotorEdoPro.cs). Atualize a fonte da Campanha.")
        return 1

    falhas = []
    for arquivo, original, adaptado, descricao in PATCHES:
        path = dst / arquivo
        if not path.is_file():
            falhas.append(f"{arquivo} não existe ({descricao})")
            continue
        texto = path.read_text(encoding="utf-8-sig")
        n = texto.count(original)
        if n != 1:
            falhas.append(f"{arquivo}: trecho esperado encontrado {n}x ({descricao})")
            continue
        path.write_text(texto.replace(original, adaptado), encoding="utf-8")
        print(f"  ok  {arquivo}: {descricao}")

    # Process.GetProcessesByName não vê processos Linux no Wine: troca em todos os arquivos.
    trocas = 0
    for cs in dst.glob("*.cs"):
        texto = cs.read_text(encoding="utf-8-sig")
        novo = texto.replace("System.Diagnostics.Process.GetProcessesByName(", "LinuxHost.ByName(")
        novo = novo.replace("Process.GetProcessesByName(", "LinuxHost.ByName(")
        if novo != texto:
            trocas += texto.count("GetProcessesByName(")
            cs.write_text(novo, encoding="utf-8")
    print(f"  ok  {trocas} verificações de processo também veem processos Linux")

    extras = Path(__file__).resolve().parent / "campanha"
    for cs in sorted(extras.glob("*.cs")):
        shutil.copy2(cs, dst / cs.name)
        print(f"  ok  {cs.name} (só Linux)")

    if falhas:
        print("ERRO: o código da Campanha mudou e estas adaptações precisam ser revistas:")
        for f in falhas:
            print("   - " + f)
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main())
