#!/usr/bin/env python3
"""Adapta o código-fonte da Campanha (Windows Forms) para rodar no Linux pelo Wine.

Uso: python3 adaptar_campanha.py <pasta Campanha de origem> <pasta de destino>

A pasta de origem (a que vem da main/do .rar) NUNCA é alterada: os arquivos são
copiados para o destino e só a cópia recebe as mudanças. Assim, uma versão nova da
main pode ser colocada no lugar e adaptada de novo sem conflito.

Mudanças aplicadas:
  1. Program.cs: encontra e abre o executável Linux "EDOPro" (sem .exe).
  2. LocalDuelMonitor.cs: sem Npcap, lê a captura .pcap feita pelo tcpdump (EDOCAMP_PCAP).
  3. Campanha.csproj: inclui o SQLite (e_sqlite3) para substituir o winsqlite3.dll
     do Windows 10/11, que o Wine não tem (usado pela forja Legendary, v0.7+).

Se algum trecho esperado não for encontrado (o código mudou demais), o script para
com uma mensagem dizendo qual adaptação precisa ser revista.
"""
import shutil
import sys
from pathlib import Path

IGNORAR = shutil.ignore_patterns("bin", "obj", "out", "out-*")

MONITOR_LINUX = r'''    // [linux] Sem Npcap (Wine): o 2_ABRIR_CAMPANHA.sh roda o tcpdump no Linux gravando um .pcap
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
    void RunNpcap(){IntPtr p=IntPtr.Zero;try{'''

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
     "    void Run(){IntPtr p=IntPtr.Zero;try{",
     MONITOR_LINUX,
     "monitor de duelos via tcpdump"),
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

    if falhas:
        print("ERRO: o código da Campanha mudou e estas adaptações precisam ser revistas:")
        for f in falhas:
            print("   - " + f)
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main())
