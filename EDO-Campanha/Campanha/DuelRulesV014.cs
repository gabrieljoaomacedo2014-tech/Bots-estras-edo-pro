using System.Drawing;
using System.Text.Json;
using System.Windows.Forms;

internal static class DuelPreferences {
    internal static int NormalizeLP(int value) => value == 4000 ? 4000 : 8000;
    internal static bool EditorConfirmed(string trace) => trace.Contains("Collection whitelist applied:", StringComparison.Ordinal);
    internal static bool CanRetryEditor(string trace, double seconds, int exitCode) =>
        exitCode == 0 && seconds < 30 && !EditorConfirmed(trace) &&
        trace.Contains("Campaign engine hotfix 2", StringComparison.Ordinal) &&
        !trace.Contains("Collection whitelist missing", StringComparison.OrdinalIgnoreCase) &&
        !trace.Contains("step=10", StringComparison.Ordinal);
    internal static void SelfTest() {
        static void Check(bool ok, string what) { if (!ok) throw new Exception("Regras/editor: " + what); }
        Check(NormalizeLP(4000)==4000 && NormalizeLP(8000)==8000 && NormalizeLP(9000)==8000, "PV permitidos");
        Check(JsonSerializer.Deserialize<SaveData>("{}")!.DuelStartLP==8000,"save antigo");
        var save=JsonSerializer.Deserialize<SaveData>(JsonSerializer.Serialize(new SaveData { DuelStartLP=4000, Coins=123 }))!;
        Check(save.DuelStartLP==4000 && save.Coins==123,"persistência sem alterar saldo");
        const string startup="Campaign engine hotfix 2\nstep=1\nstep=8\nstep=9\n";
        Check(CanRetryEditor(startup, 3, 0), "fechamento prematuro");
        Check(!CanRetryEditor(startup+"Collection whitelist applied: Minha Colecao", 3, 0),"saída voluntária");
        Check(!CanRetryEditor(startup+"Collection whitelist missing: editor closed", 3, 0),"whitelist ausente");
        Check(!CanRetryEditor(startup+"step=10", 3, 0),"erro explícito");
        Check(!CanRetryEditor(startup, 31, 0) && !CanRetryEditor(startup, 3, 1) && !CanRetryEditor("", 3, 0),"limites de recuperação");
    }
}

public partial class Campaign {
    readonly RadioButton rules4000 = new() { Text="4.000 PV — duelo mais rápido", Dock=DockStyle.Fill, ForeColor=EDOTheme.Ink, Font=new Font("Segoe UI",12,FontStyle.Bold) };
    readonly RadioButton rules8000 = new() { Text="8.000 PV — duelo tradicional", Dock=DockStyle.Fill, ForeColor=EDOTheme.Ink, Font=new Font("Segoe UI",12,FontStyle.Bold) };
    readonly Label rulesCurrent=EDOTheme.Label("",12,EDOTheme.Gold,true);
    Control BuildDuelRulesPage() {
        var page=DashboardLayout(1,6);FixedRows(page,44,48,54,54,54,-1);
        page.Controls.Add(EDOTheme.Label("Pontos de Vida iniciais",19,EDOTheme.Gold,true),0,0);
        page.Controls.Add(rulesCurrent,0,1);
        page.Controls.Add(rules8000,0,2);page.Controls.Add(rules4000,0,3);
        var apply=new Button { Text="Salvar regra de duelo" };EDOTheme.Button(apply,true);
        apply.Click+=(_,_)=>{Safe(()=>{
            if(loading || state.Pending!="" || editorSession || quickActiveV015) throw new Exception("Finalize o duelo ou editor antes de alterar a regra.");
            var running=System.Diagnostics.Process.GetProcessesByName(EngineName).Concat(System.Diagnostics.Process.GetProcessesByName(PersistentNameV015)).ToArray();
            bool busy=running.Any(proc=>(warmProcessV015==null||proc.Id!=warmProcessV015.Id)&&!OwnPersistentV015(proc.Id));foreach(var proc in running)proc.Dispose();
            if(busy)throw new Exception("Feche o EDOPro-campanha antes de alterar a regra.");
            state.DuelStartLP=rules4000.Checked?4000:8000;
            Save();status.Text=$"Regra salva: {state.DuelStartLP:N0} PV nos próximos Quick Duels.";
        });RefreshDuelRules();};
        page.Controls.Add(apply,0,4);
        page.Controls.Add(EDOTheme.Label("A regra vale para os dois duelistas no Quick Duel. Mão inicial: 5 cartas. Compra: 1 por turno conforme as regras do motor. Duelos LAN criados manualmente continuam usando as configurações da sala.",11,EDOTheme.Muted),0,5);
        return Section("Regras predefinidas • Quick Duel",page);
    }
    void RefreshDuelRules() {
        int lp=DuelPreferences.NormalizeLP(state.DuelStartLP);
        rules4000.Checked=lp==4000;rules8000.Checked=lp==8000;
        rulesCurrent.Text=$"Regra ativa: {lp:N0} PV";
        quickDuelButton.Text=$"⚔ Quick Duel\n{lp:N0} PV";
    }
}
