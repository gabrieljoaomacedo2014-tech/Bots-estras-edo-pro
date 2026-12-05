using System.Diagnostics;
using System.Runtime.InteropServices;

// A session-scoped guard: no dependency on the motor's exact trace version,
// and no early return merely because a previous/present duel has a pending result.
internal sealed class QuickLobbyExitGuard {
    long? disconnectedAt;
    internal bool LobbySeen { get; private set; }
    internal bool HostClosed { get; private set; }
    internal bool DuelStarted { get; private set; }
    internal bool Observe(bool? connected, bool hostClosed, bool started, long milliseconds) {
        DuelStarted |= started;
        if (hostClosed) { HostClosed=true; LobbySeen=true; }
        if (connected == true) { LobbySeen=true; disconnectedAt=null; return false; }
        if (!LobbySeen || connected == null) { disconnectedAt=null; return false; }
        disconnectedAt ??= milliseconds;
        // Keep the normal duel result/monitor flow time to finish.
        return milliseconds-disconnectedAt.Value >= (DuelStarted ? 3500 : 1200);
    }
    internal static void SelfTest() {
        static void Check(bool x,string why) { if(!x)throw new Exception("Saída Host: "+why); }
        var g=new QuickLobbyExitGuard();
        Check(!g.Observe(false,false,false,0)&&!g.Observe(false,false,false,10000),"não fechar durante abertura");
        Check(!g.Observe(true,false,false,10100),"sala conectada");
        Check(!g.Observe(false,true,false,10200)&&!g.Observe(false,false,false,11399),"aguardar saída");
        Check(g.Observe(false,false,false,11400),"Sair do Host fecha");
        g=new();Check(!g.Observe(false,true,false,0)&&g.Observe(false,false,false,1200),"FIN antes da primeira amostra TCP");
        g=new();Check(!g.Observe(true,false,false,0)&&!g.Observe(false,false,false,200)&&!g.Observe(null,false,false,5000)&&!g.Observe(false,false,false,5200),"erro de leitura não é saída");
        Check(!g.Observe(true,false,false,8000),"conexão recuperada");
        g=new();Check(!g.Observe(true,false,true,0)&&!g.Observe(true,false,true,9000),"duelo em andamento protegido");
        Check(!g.Observe(false,true,true,10000)&&!g.Observe(false,false,true,13499)&&g.Observe(false,false,true,13500),"saída após duelo");
        g=new();Check(!g.Observe(true,false,false,0)&&!g.Observe(false,false,false,10)&&!g.Observe(true,false,false,1500),"queda breve não fecha");
        var table=new QuickTcpSnapshot(new(){(45123,7911),(7911,45123),(7911,45124)},new(){7911});
        Check(table.HostClients(7911).SetEquals(new[]{45123}),"não confundir socket do bot com cliente Host");
        table=new QuickTcpSnapshot(new(){(45123,8123),(8123,45123)},new(){8123});
        Check(table.HostClients(7911).SetEquals(new[]{45123}),"porta personalizada");
        ProtocolObserver.HostExitSelfTest();
    }
}
internal sealed record QuickTcpSnapshot(HashSet<(int Local,int Remote)> Connections,HashSet<int> Listeners) {
    internal HashSet<int> HostClients(int port) => Connections.Where(r=>r.Remote==port||
        (Listeners.Contains(r.Remote)&&Connections.Contains((r.Remote,r.Local)))).Select(r=>r.Local).ToHashSet();
}
internal static class QuickLobbyTcp {
    [DllImport("iphlpapi.dll")] static extern uint GetExtendedTcpTable(IntPtr table,ref int size,[MarshalAs(UnmanagedType.Bool)] bool order,int family,int tableClass,uint reserved);
    internal static QuickTcpSnapshot? Read(int pid) {
        try {
            int size=0;GetExtendedTcpTable(IntPtr.Zero,ref size,false,2,5,0);
            for(int attempt=0;attempt<3;attempt++) {
                if(size<4||size>16_000_000)return null;
                int capacity=size;var table=Marshal.AllocHGlobal(capacity);
                try {
                    uint rc=GetExtendedTcpTable(table,ref size,false,2,5,0);
                    if(rc==122)continue;if(rc!=0)return null;
                    int count=Marshal.ReadInt32(table);if(count<0||4L+24L*count>capacity||4L+24L*count>size)return null;
                    var rows=new HashSet<(int Local,int Remote)>();var listeners=new HashSet<int>();
                    int ReadPort(IntPtr row,int offset)=>(Marshal.ReadByte(row,offset)<<8)|Marshal.ReadByte(row,offset+1);
                    for(int i=0;i<count;i++) {
                        var row=IntPtr.Add(table,4+i*24);
                        if(Marshal.ReadInt32(row,20)!=pid)continue;
                        int state=Marshal.ReadInt32(row,0);
                        if(state==2)listeners.Add(ReadPort(row,8));
                        if(state!=5||Marshal.ReadByte(row,4)!=127||Marshal.ReadByte(row,12)!=127)continue;
                        rows.Add((ReadPort(row,8),ReadPort(row,16)));
                    }
                    return new(rows,listeners);
                } finally {Marshal.FreeHGlobal(table);}
            }
        } catch { }
        return null;
    }
}
public partial class Campaign {
    async Task WatchQuickDuelExitAsync(Process process,string edo,int port,LocalDuelMonitor? sessionMonitor,DateTime launchedUtc,bool hideStartup=false) {
        using(process) {
            var guard=new QuickLobbyExitGuard();var clock=Stopwatch.StartNew();
            string trace=Path.Combine(edo,"campanha-quickduel.log"),diagnostic=Path.Combine(edo,"campanha-saida-host.log");
            var hostPorts=new HashSet<int>();bool notified=false,hostClosed=false,started=false,logged=false;
            bool revealed=!hideStartup;
            void Report(string msg) { try { File.AppendAllText(diagnostic,$"{DateTime.Now:HH:mm:ss.fff} {msg}{Environment.NewLine}"); } catch { } }
            try {
                try { File.WriteAllText(diagnostic,$"Quick Duel Host v3 (passivo) PID={process.Id}; porta monitor={port}{Environment.NewLine}"); } catch { }
                while(!process.HasExited && !IsDisposed && !Disposing) {
                    await Task.Delay(200);
                    if(IsDisposed||Disposing||process.HasExited)break;
                    var log=ReadEditorTrace(trace);
                    if(!revealed){
                        if(EnginePreviewV015.RevealQuick(log,clock.ElapsedMilliseconds)){
                            if(EngineWindowV015.Reveal(process.Id)){revealed=true;Report("Janela exibida após "+clock.ElapsedMilliseconds+" ms.");}
                        }else EngineWindowV015.Hide(process.Id);
                    }
                    var lines=log.Split('\n').Select(s=>s.Trim()).ToHashSet();
                    bool traceLobby=lines.Contains("step=6");
                    started |= lines.Contains("step=7") || state.Pending!="";
                    var snapshot=QuickLobbyTcp.Read(process.Id);
                    if(snapshot!=null)hostPorts.UnionWith(snapshot.HostClients(port));
                    // Npcap signals come from the actual local host stream, not the bot.
                    // Match the PID's observed port, or a fresh host event in this session's
                    // confirmed lobby (fast Sair before the first TCP sample).
                    if(sessionMonitor!=null)while(sessionMonitor.HostSignals.TryDequeue(out var signal)) {
                        if(signal.Utc<launchedUtc||(!hostPorts.Contains(signal.ClientPort)&&!traceLobby))continue;
                        hostPorts.Add(signal.ClientPort);
                        if(signal.Kind=="start")started=true;
                        if(signal.Kind=="exit") {hostClosed=true;Report("Host encerrou a conexão: "+signal.ClientPort);}
                    }
                    bool? connected=snapshot==null?null:snapshot.Connections.Any(r=>hostPorts.Contains(r.Local));
                    // If the native capture confirmed the host disconnected, a failed
                    // TCP query still does not need to block normal WM_CLOSE indefinitely.
                    if(connected==null&&hostClosed)connected=false;
                    if(!logged&&(connected==true||hostClosed)) {logged=true;Report("Sala do Host identificada.");}
                    bool cancel=guard.Observe(connected,hostClosed,started,clock.ElapsedMilliseconds);
                    if(connected==true)notified=false;
                    if(cancel&&!notified) {
                        notified=true;Report("Conexao encerrada; monitor passivo, nenhum fechamento solicitado.");
                        if(!IsDisposed&&!Disposing&&state.Pending=="")status.Text="Sala desconectada. Se o motor antigo voltar ao menu, feche sua janela manualmente.";
                    }
                }
                if(process.HasExited) {
                    EngineExitV0152.Record(edo,process,"Quick Duel",clock.ElapsedMilliseconds,ReadEditorTrace(trace));
                    if(!IsDisposed&&!Disposing&&state.Pending=="")status.Text=process.ExitCode==0?"Quick Duel encerrado.":"Motor encerrou com código "+process.ExitCode+". Consulte campanha-processos.log.";
                }
            } catch(Exception ex) {
                Report(ex.ToString());
                if(!IsDisposed&&!Disposing)status.Text="Saída do Quick Duel: "+ex.Message;
            } finally {
                try{if(!revealed&&!process.HasExited)EngineWindowV015.Reveal(process.Id);if(File.Exists(trace))File.Copy(trace,trace+".last-duel",true);}catch{}
                FinishQuickPreviewV015();
            }
        }
    }
}
