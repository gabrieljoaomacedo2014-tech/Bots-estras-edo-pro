using System.Diagnostics;
using System.Text.Json.Nodes;
using System.Windows.Forms;

internal static class PersistentProtocolV015 {
    internal static int Step(string trace,string session) {
        var lines=trace.Split('\n').Select(x=>x.Trim()).ToArray();
        if(!lines.Contains("session="+session))return -1;
        int step=-1;
        foreach(string line in lines)if(line.StartsWith("step=")&&int.TryParse(line.AsSpan(5),out int n))step=n;
        return step;
    }
    internal static void SelfTest(){
        const string log="session=abc\nstep=1\nstep=8\nstep=11\n";
        if(Step(log,"abc")!=11||Step(log,"other")!=-1||Step("session=abc\nstep=11\nstep=2\n","abc")!=2)throw new Exception("Motor persistente: protocolo inválido.");
    }
}
public partial class Campaign {
    const string PersistentNameV015="EDOPro-campanha-persistente";
    Process? persistentProcessV015;
    string persistentRootV015="",persistentCommandV015="",persistentSessionV015="";
    bool persistentReadyV015,persistentShowingV015,persistentFailedV015;
    Stopwatch? persistentClockV015;
    string PersistentExeV015=>Path.Combine(state.Edo,PersistentNameV015+".exe");
    bool UsePersistentV015=>WarmEnabledV015&&File.Exists(PersistentExeV015);
    bool OwnPersistentV015(int pid)=>persistentProcessV015!=null&&persistentProcessV015.Id==pid;
    void PersistentTickV015(){
        if(IsDisposed||Disposing)return;
        try {
            if(persistentProcessV015 is { } p){
                if(p.HasExited){PersistentClearV015();persistentFailedV015=true;SetWarmStatusV015("Motor persistente encerrou; desative e reative a opção para tentar novamente.");return;}
                if(!editorSession&&!quickActiveV015&&(!UsePersistentV015||!string.Equals(persistentRootV015,state.Edo,StringComparison.OrdinalIgnoreCase))){ClosePersistentV015();return;}
                string trace=ReadEditorTrace(Path.Combine(persistentRootV015,"campanha-quickduel.log"));
                int step=PersistentProtocolV015.Step(trace,persistentSessionV015);
                if(step==11){
                    EngineWindowV015.Hide(p.Id);
                    bool returned=editorSession||quickActiveV015;
                    persistentReadyV015=EngineWindowV015.Hidden(p.Id);persistentShowingV015=false;
                    editorSession=false;quickActiveV015=false;deckEditButton.Enabled=true;quickDuelButton.Enabled=true;
                    if(returned){status.Text="Sessão encerrada. Motor preservado em segundo plano.";Activate();}
                    SetWarmStatusV015(persistentReadyV015?"Motor persistente: pronto (PID "+p.Id+")":"Motor persistente: ocultando janela");
                    return;
                }
                if(step==10||(!persistentShowingV015&&persistentClockV015!.ElapsedMilliseconds>60000)){
                    if(!persistentShowingV015)EngineWindowV015.Reveal(p.Id);persistentShowingV015=true;persistentFailedV015=true;
                    SetWarmStatusV015("Motor persistente: falha/timeout. Consulte campanha-quickduel.log e feche a janela do motor.");return;
                }
                if(!persistentShowingV015){
                    if((editorSession&&step==8&&EnginePreviewV015.ReadyEditor(trace))||(quickActiveV015&&(step==6||step==7))){
                        if(EngineWindowV015.Reveal(p.Id)){persistentShowingV015=true;SetWarmStatusV015(editorSession?"Motor persistente: editor ativo":"Motor persistente: Quick Duel ativo");}
                    }else EngineWindowV015.Hide(p.Id);
                }
                return;
            }
            if(!UsePersistentV015||persistentFailedV015||warmProcessV015!=null||warmBusyV015||loading||editorSession||quickActiveV015||manualTransitionV015||state.Pending!=""||pool.Count==0||!state.Starter||OtherGameRunningV015())return;
            persistentRootV015=state.Edo;persistentSessionV015=Guid.NewGuid().ToString("N");
            persistentCommandV015="campanha-persistente-"+Guid.NewGuid().ToString("N")+".json";
            var spec=new JsonObject{["mode"]="idle",["commandFile"]=persistentCommandV015,["session"]=persistentSessionV015};
            string initial=Path.Combine(persistentRootV015,EngineSession);
            File.WriteAllText(initial,spec.ToJsonString());
            var psi=new ProcessStartInfo(PersistentExeV015){WorkingDirectory=persistentRootV015,UseShellExecute=false,WindowStyle=ProcessWindowStyle.Hidden};
            psi.ArgumentList.Add("-campaign");psi.ArgumentList.Add(EngineSession);
            persistentClockV015=Stopwatch.StartNew();persistentReadyV015=false;persistentShowingV015=false;
            persistentProcessV015=Process.Start(psi)??throw new Exception("Motor não iniciou.");
            EngineWindowV015.Hide(persistentProcessV015.Id);SetWarmStatusV015("Motor persistente: carregando");
        }catch(Exception ex){persistentFailedV015=true;SetWarmStatusV015("Motor persistente: "+ex.Message);}
    }
    void PersistentClearV015(){
        try{if(persistentCommandV015!="")File.Delete(Path.Combine(persistentRootV015,persistentCommandV015));}catch{}
        persistentProcessV015?.Dispose();persistentProcessV015=null;persistentReadyV015=false;persistentShowingV015=false;editorSession=false;quickActiveV015=false;
        if(!IsDisposed&&!Disposing){deckEditButton.Enabled=true;quickDuelButton.Enabled=true;}
    }
    void ClosePersistentV015(){
        var p=persistentProcessV015;if(p==null)return;
        if(editorSession||quickActiveV015)throw new Exception("Saia da sessão do motor antes de fechar a campanha.");
        try{if(!p.HasExited){EngineWindowV015.Close(p.Id);if(!p.WaitForExit(2000))p.Kill(entireProcessTree:false);}}finally{PersistentClearV015();}
    }
    bool PersistentCanSendV015()=>persistentReadyV015&&persistentProcessV015!=null&&!persistentProcessV015.HasExited&&!persistentFailedV015;
    void SendPersistentV015(JsonObject spec,bool editor,string message){
        if(!PersistentCanSendV015())throw new Exception("Motor ainda não está pronto. Confira o indicador no cabeçalho.");
        var token=Guid.NewGuid().ToString("N");spec["session"]=token;spec["exitAfterDuel"]=false;
        string dest=Path.Combine(persistentRootV015,persistentCommandV015),tmp=dest+".tmp";
        if(File.Exists(dest))throw new Exception("Motor ainda tem um comando pendente.");
        File.WriteAllText(tmp,spec.ToJsonString());File.Move(tmp,dest);
        persistentSessionV015=token;persistentReadyV015=false;persistentShowingV015=false;persistentClockV015=Stopwatch.StartNew();
        editorSession=editor;quickActiveV015=!editor;deckEditButton.Enabled=false;quickDuelButton.Enabled=false;status.Text=message;Log(message);
    }
    void OpenPersistentEditorV015(){
        if(editorSession||quickActiveV015||manualTransitionV015)return;
        Safe(()=>{if(loading||state.Pending!=""||pool.Count==0)throw new Exception("Carregue o catálogo e finalize a sessão atual.");
            if(!PersistentCanSendV015())throw new Exception("Motor persistente ainda não está pronto.");
            Export();SendPersistentV015(new JsonObject{["mode"]="deckedit",["lflist"]=BanlistName("Campanha-Colecao.lflist.conf")},true,"Abrindo editor com Minha Coleção (motor persistente).");});
    }
}
