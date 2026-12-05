using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using System.Windows.Forms;

// Windows-only experimental presentation layer for the existing HF2 engine.
// It does NOT turn the native executable into a reusable multi-session server.
internal static class EngineWindowV015 {
    delegate bool EnumCallback(IntPtr hwnd, IntPtr data);
    [DllImport("user32.dll")] static extern bool EnumWindows(EnumCallback callback, IntPtr data);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint pid);
    [DllImport("user32.dll", CharSet=CharSet.Unicode)] static extern int GetWindowText(IntPtr hwnd, StringBuilder text, int max);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr hwnd);
    [DllImport("user32.dll")] static extern bool ShowWindowAsync(IntPtr hwnd, int command);
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr hwnd);
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr hwnd, uint msg, IntPtr wparam, IntPtr lparam);
    internal static IntPtr Find(int pid) {
        if(!OperatingSystem.IsWindows())return IntPtr.Zero;
        IntPtr match=IntPtr.Zero;
        EnumWindows((hwnd,_)=>{
            GetWindowThreadProcessId(hwnd,out uint owner);
            if(owner!=(uint)pid)return true;
            var title=new StringBuilder(512);GetWindowText(hwnd,title,title.Capacity);
            if(!title.ToString().Contains("EDOPro",StringComparison.OrdinalIgnoreCase))return true;
            match=hwnd;return false;
        },IntPtr.Zero);
        return match;
    }
    static bool Owned(IntPtr hwnd,int pid) => hwnd!=IntPtr.Zero && GetWindowThreadProcessId(hwnd,out uint owner)!=0 && owner==(uint)pid;
    internal static bool Hide(int pid) {var h=Find(pid);if(!Owned(h,pid))return false;if(IsWindowVisible(h))ShowWindowAsync(h,0);return true;}
    internal static bool Hidden(int pid) {var h=Find(pid);return Owned(h,pid)&&!IsWindowVisible(h);}
    internal static bool Reveal(int pid) {var h=Find(pid);if(!Owned(h,pid))return false;ShowWindowAsync(h,5);SetForegroundWindow(h);return true;}
    internal static bool Close(int pid) {var h=Find(pid);return Owned(h,pid)&&PostMessage(h,0x0010,IntPtr.Zero,IntPtr.Zero);}
}
internal static class EnginePreviewV015 {
    internal static bool AllowBackground(bool enabled,bool windows,bool persistentAvailable)=>enabled&&windows&&persistentAvailable;
    internal static bool ReadyEditor(string trace)=>DuelPreferences.EditorConfirmed(trace)&&!Error(trace);
    internal static bool ReadyLobby(string trace)=>HasStep(trace,6)||HasStep(trace,7);
    internal static bool Error(string trace)=>HasStep(trace,10)||trace.Contains("Collection whitelist missing",StringComparison.OrdinalIgnoreCase);
    static bool HasStep(string trace,int step)=>trace.Split('\n').Any(x=>x.Trim()==$"step={step}");
    internal static bool RevealQuick(string trace,long elapsed)=>ReadyLobby(trace)||Error(trace)||elapsed>=18000;
    internal static bool WarmUsable(string? prepared,string? current,bool alive)=>alive&&prepared!=null&&prepared==current;
    internal static string? Stamp(string root) {
        try {
            using var hash=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            void Add(string s)=>hash.AppendData(Encoding.UTF8.GetBytes(s+"\n"));
            Add(Path.GetFullPath(root).ToUpperInvariant());
            foreach(var name in new[]{"Campanha-Colecao.lflist.conf","Campanha-Era.lflist.conf"}) {
                var path=Path.Combine(root,"lflists",name);if(!File.Exists(path))return null;
                Add(name);hash.AppendData(File.ReadAllBytes(path));
            }
            var deck=Path.Combine(root,"deck");if(Directory.Exists(deck))foreach(var file in Directory.GetFiles(deck,"*.ydk").OrderBy(x=>x,StringComparer.OrdinalIgnoreCase)) {
                var f=new FileInfo(file);Add(f.Name);Add(f.Length.ToString());Add(f.LastWriteTimeUtc.Ticks.ToString());
            }
            var engine=new FileInfo(Path.Combine(root,"EDOPro-campanha.exe"));if(!engine.Exists)return null;
            Add(engine.Length.ToString());Add(engine.LastWriteTimeUtc.Ticks.ToString());
            return Convert.ToHexString(hash.GetHashAndReset());
        }catch{return null;}
    }
    internal static void SelfTest(){
        static void Check(bool v,string why){if(!v)throw new Exception("Motor preview: "+why);}
        Check(!AllowBackground(true,true,false)&&!AllowBackground(false,true,true)&&!AllowBackground(true,false,true)&&AllowBackground(true,true,true),"pré-carga somente com motor persistente e opção explícita");
        Check(!ReadyEditor("step=8\n")&&ReadyEditor("step=8\nCollection whitelist applied: Campanha - Minha Colecao\n"),"confirmação real do editor");
        Check(!ReadyEditor("Collection whitelist applied: Minha Colecao\nstep=10\n"),"falha invalida confirmação");
        Check(!RevealQuick("step=5\n",17999)&&RevealQuick("step=5\n",18000)&&RevealQuick("step=6\n",0)&&RevealQuick("step=10\n",0),"revelar lobby, erro ou timeout");
        Check(!ReadyLobby("step=60\n"),"etapa exata");
        Check(WarmUsable("a","a",true)&&!WarmUsable("a","b",true)&&!WarmUsable(null,null,true)&&!WarmUsable("a","a",false),"invalidar cache");
        var tmp=Path.Combine(Path.GetTempPath(),"edo-preview-test-"+Guid.NewGuid().ToString("N"));
        try {
            Directory.CreateDirectory(Path.Combine(tmp,"lflists"));Directory.CreateDirectory(Path.Combine(tmp,"deck"));
            File.WriteAllText(Path.Combine(tmp,"EDOPro-campanha.exe"),"fixture");
            var collection=Path.Combine(tmp,"lflists","Campanha-Colecao.lflist.conf");
            File.WriteAllText(collection,"!Minha Colecao\n$whitelist\n1 1\n");
            File.WriteAllText(Path.Combine(tmp,"lflists","Campanha-Era.lflist.conf"),"!Era\n$whitelist\n1 3\n");
            var a=Stamp(tmp);Check(a!=null&&a==Stamp(tmp),"stamp estável");
            File.WriteAllText(collection,"!Minha Colecao\n$whitelist\n1 2\n");Check(a!=Stamp(tmp),"alteração de cópias");
            var b=Stamp(tmp);File.WriteAllText(Path.Combine(tmp,"deck","teste.ydk"),"#main\n1\n");Check(b!=Stamp(tmp),"novo deck");
            File.Delete(collection);Check(Stamp(tmp)==null,"lista ausente");
        }finally{Directory.Delete(tmp,true);}
    }
}
public partial class Campaign {
    readonly System.Windows.Forms.Timer warmTimerV015=new(){Interval=200};
    readonly CheckBox warmOptionV015=new(){Text="Motor persistente (experimental; requer executável próprio)",AutoSize=false,Dock=DockStyle.Fill,ForeColor=EDOTheme.Ink};
    readonly Label warmStatusV015=EDOTheme.Label("Motor: aguardando",10,EDOTheme.Muted);
    string WarmPreferencePath=>Path.Combine(Home,"motor-preview-v0152.txt");
    Process? warmProcessV015;
    string? warmStampV015;
    string warmRootV015="";
    Stopwatch? warmClockV015;
    bool warmReadyV015,warmFaultV015,warmBusyV015,quickActiveV015,warmInitializedV015,manualTransitionV015;
    long warmNextV015,warmLastCheckV015;
    bool WarmEnabledV015=>false; // Stability hotfix: intentionally cold sessions.
    bool HasWarmV015=>warmProcessV015!=null;
    void SetWarmStatusV015(string text) {
        if(IsDisposed||Disposing||warmStatusV015.Text==text)return;warmStatusV015.Text=text;
        dashboardTips.SetToolTip(warmStatusV015,text);
        UpdateDashboardStatus();
    }
    string WarmBadgeV015()=>UsePersistentV015?(persistentReadyV015?"● Motor pronto":persistentFailedV015?"! Motor: falha":editorSession?"● Editor ativo":quickActiveV015?"● Quick Duel ativo":"○ Motor persistente") : !WarmEnabledV015?"":warmReadyV015?"● Editor pronto":warmProcessV015!=null?"○ Pré-carregando editor":quickActiveV015?"● Quick Duel ativo":editorSession?"● Editor ativo":"";
    Control BuildWarmSettingsV015(){
        var panel=DashboardLayout(1,2);FixedRows(panel,34,30);
        panel.Controls.Add(warmOptionV015,0,0);panel.Controls.Add(warmStatusV015,0,1);return panel;
    }
    void InitializeWarmV015(){
        if(warmInitializedV015)return;warmInitializedV015=true;
        try{warmOptionV015.Checked=File.Exists(WarmPreferencePath)&&File.ReadAllText(WarmPreferencePath).Trim()=="on";}catch{warmOptionV015.Checked=false;}
        warmOptionV015.Checked=false;warmOptionV015.Enabled=false;
        warmOptionV015.CheckedChanged+=async (_,_)=>{
            try{File.WriteAllText(WarmPreferencePath,warmOptionV015.Checked?"on":"off");}catch(Exception ex){status.Text="Preferência do motor: "+ex.Message;}
            warmFaultV015=false;persistentFailedV015=false;
            if(IsDisposed||Disposing)return;
            if(!WarmEnabledV015){try{await ReleaseWarmV015Async();}catch(Exception ex){status.Text=ex.Message;}SetWarmStatusV015("Motor: pré-carregamento desativado");}
            else {warmNextV015=Environment.TickCount64;SetWarmStatusV015("Motor: aguardando preparação");}
        };
        warmTimerV015.Tick+=(_,_)=>WarmTickV015();warmNextV015=Environment.TickCount64+1200;warmTimerV015.Start();
        FormClosing+=(_,e)=>{if(persistentProcessV015!=null&&(editorSession||quickActiveV015)){e.Cancel=true;status.Text="Saia do editor ou duelo antes de fechar a campanha.";}};
        FormClosed+=(_,_)=>{warmTimerV015.Stop();warmTimerV015.Dispose();CloseHiddenOnShutdownV015();try{ClosePersistentV015();}catch{}};
    }
    bool OtherGameRunningV015(){
        foreach(string name in new[]{EngineName,PersistentNameV015,"EDOPro","ygoprodll","ygopro"}){
            var running=Process.GetProcessesByName(name);try{if(running.Any(p=>(warmProcessV015==null||p.Id!=warmProcessV015.Id)&&!OwnPersistentV015(p.Id)))return true;}finally{foreach(var p in running)p.Dispose();}
        }return false;
    }
    void WarmTickV015(){
        if(IsDisposed||Disposing||warmBusyV015)return;
        if(UsePersistentV015||persistentProcessV015!=null){if(warmProcessV015!=null){_=InvalidateWarmV015Async();return;}PersistentTickV015();return;}
        if(warmProcessV015==null){SetWarmStatusV015(File.Exists(PersistentExeV015)?"Motor: modo seguro, abertura normal":"Motor: modo seguro; persistente não instalado");return;}
        try {
            var now=Environment.TickCount64;
            if(warmProcessV015 is { } p){
                if(p.HasExited){ClearWarmV015();warmFaultV015=true;SetWarmStatusV015("Motor: pré-carga falhou; abertura normal disponível");return;}
                EngineWindowV015.Hide(p.Id);
                if(now-warmLastCheckV015>=1000){warmLastCheckV015=now;
                    if(!WarmEnabledV015||loading||state.Pending!=""||OtherGameRunningV015()||!string.Equals(warmRootV015,state.Edo,StringComparison.OrdinalIgnoreCase)||!EnginePreviewV015.WarmUsable(warmStampV015,EnginePreviewV015.Stamp(state.Edo),true)){
                        _=InvalidateWarmV015Async();return;
                    }
                }
                string trace=ReadEditorTrace(Path.Combine(warmRootV015,"campanha-quickduel.log"));
                if(EnginePreviewV015.Error(trace)||(!warmReadyV015&&warmClockV015!.ElapsedMilliseconds>30000)){
                    warmFaultV015=true;_=InvalidateWarmV015Async();return;
                }
                if(!warmReadyV015&&EnginePreviewV015.ReadyEditor(trace)&&EngineWindowV015.Hidden(p.Id)){warmReadyV015=true;SetWarmStatusV015($"Motor: editor pronto ({warmClockV015!.Elapsed.TotalSeconds:F1}s)");}
                return;
            }
            if(!WarmEnabledV015||warmFaultV015||now<warmNextV015||loading||editorSession||quickActiveV015||manualTransitionV015||state.Pending!=""||pool.Count==0||!state.Starter)return;
            if(FindEngine()==null||OtherGameRunningV015())return;
            // Lists are exported by normal campaign operations. No new purchase or duel is triggered.
            var stamp=EnginePreviewV015.Stamp(state.Edo);if(stamp==null)return;
            var spec=new JsonObject{["mode"]="deckedit",["lflist"]=BanlistName("Campanha-Colecao.lflist.conf")};
            warmRootV015=state.Edo;warmStampV015=stamp;warmClockV015=Stopwatch.StartNew();warmLastCheckV015=now;
            warmProcessV015=StartEngine(spec,"Pré-carregando editor…",editor:true,hidden:true,quiet:true);
            warmReadyV015=false;SetWarmStatusV015("Motor: preparando editor em segundo plano");
        }catch(Exception ex){warmFaultV015=true;SetWarmStatusV015("Motor: pré-carga indisponível; abertura normal");status.Text="Pré-carga: "+ex.Message;if(HasWarmV015)_=InvalidateWarmV015Async();}
    }
    async Task InvalidateWarmV015Async(){try{await ReleaseWarmV015Async();SetWarmStatusV015(warmFaultV015?"Motor: pré-carga indisponível; abertura normal":"Motor: aguardando atualização");}catch(Exception ex){warmFaultV015=true;status.Text="Pré-carga: "+ex.Message;}}
    void ClearWarmV015(){warmProcessV015?.Dispose();warmProcessV015=null;warmStampV015=null;warmReadyV015=false;warmClockV015=null;warmNextV015=Environment.TickCount64+1200;}
    async Task ReleaseWarmV015Async(){
        // A concurrent timer cleanup may be in progress. Do not start another motor until it finishes.
        for(int i=0;warmBusyV015&&i<40;i++)await Task.Delay(100);
        if(warmBusyV015)throw new Exception("Aguarde o encerramento da pré-carga.");
        var p=warmProcessV015;if(p==null)return;warmBusyV015=true;warmReadyV015=false;
        try {
            var sw=Stopwatch.StartNew();long sent=-1000;
            while(!p.HasExited&&sw.ElapsedMilliseconds<2500){if(sw.ElapsedMilliseconds-sent>=500){EngineWindowV015.Close(p.Id);sent=sw.ElapsedMilliseconds;}await Task.Delay(100);}
            if(!p.HasExited){
                // Only the never-presented editor created by this application; no user edits or duel.
                p.Kill(entireProcessTree:false);
                using var cts=new CancellationTokenSource(3000);await p.WaitForExitAsync(cts.Token);
            }
            ClearWarmV015();
        }finally{warmBusyV015=false;}
    }
    void CloseHiddenOnShutdownV015(){
        var p=warmProcessV015;if(p==null)return;
        try{if(!p.HasExited){EngineWindowV015.Close(p.Id);if(!p.WaitForExit(1500))p.Kill(entireProcessTree:false);}}catch{}finally{ClearWarmV015();}
    }
    async Task<Process?> TakeWarmEditorV015Async(){
        if(warmBusyV015||warmProcessV015==null)return null;
        var p=warmProcessV015;
        if(!string.Equals(warmRootV015,state.Edo,StringComparison.OrdinalIgnoreCase)||!EnginePreviewV015.WarmUsable(warmStampV015,EnginePreviewV015.Stamp(state.Edo),!p.HasExited)){await ReleaseWarmV015Async();return null;}
        warmBusyV015=true;
        try {
            var sw=Stopwatch.StartNew();var trace=Path.Combine(warmRootV015,"campanha-quickduel.log");
            while(!p.HasExited&&sw.ElapsedMilliseconds<20000&&!IsDisposed&&!Disposing){
                if(EnginePreviewV015.Error(ReadEditorTrace(trace)))break;
                if(EnginePreviewV015.ReadyEditor(ReadEditorTrace(trace))){
                    if(!EnginePreviewV015.WarmUsable(warmStampV015,EnginePreviewV015.Stamp(state.Edo),!p.HasExited))break;
                    if(!EngineWindowV015.Reveal(p.Id)){await Task.Delay(100);continue;}
                    // Transfer ownership to the normal editor lifecycle; timer must never hide it again.
                    warmProcessV015=null;warmStampV015=null;warmReadyV015=false;warmClockV015=null;
                    SetWarmStatusV015($"Motor: exibição solicitada ({sw.ElapsedMilliseconds} ms após clique)");return p;
                }
                EngineWindowV015.Hide(p.Id);await Task.Delay(100);
            }
        }finally{warmBusyV015=false;}
        await ReleaseWarmV015Async();return null;
    }
    async Task QuickDuelPreviewV015Async(){
        if(quickActiveV015||editorSession||manualTransitionV015)return;
        if(UsePersistentV015){Safe(()=>{if(!PersistentCanSendV015())throw new Exception("Motor persistente ainda não está pronto.");QuickDuel();});return;}
        quickActiveV015=true;quickDuelButton.Enabled=false;status.Text="Preparando Quick Duel…";
        bool launched=false;
        try{await ReleaseWarmV015Async();if(IsDisposed||Disposing)return;QuickDuel();launched=true;}
        catch(Exception ex){if(!IsDisposed&&!Disposing)status.Text="Quick Duel: "+ex.Message;}
        finally{if(!launched)FinishQuickPreviewV015();}
    }
    void FinishQuickPreviewV015(){quickActiveV015=false;warmNextV015=Environment.TickCount64+1500;if(!IsDisposed&&!Disposing){quickDuelButton.Enabled=true;UpdateDashboardStatus();}}
    async Task OpenOriginalPreviewV015Async(){
        if(quickActiveV015||editorSession||manualTransitionV015)return;
        manualTransitionV015=true;
        try{ClosePersistentV015();await ReleaseWarmV015Async();if(!IsDisposed&&!Disposing)LaunchEdo();}catch(Exception ex){if(!IsDisposed&&!Disposing)status.Text=ex.Message;}finally{manualTransitionV015=false;warmNextV015=Environment.TickCount64+2000;}
    }
}
