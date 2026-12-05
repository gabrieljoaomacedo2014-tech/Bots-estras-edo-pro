using System.Diagnostics;
using System.Drawing;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Windows.Forms;

// [extensão] EDOPro como motor de duelo.
// Usa o EDOPro modificado ("EDOPro-campanha", compilado por linux/edopro/compilar-edopro.sh),
// que aceita "-campaign arquivo.json" e abre direto:
//   - numa sala local com o WindBot do duelista sentado (Quick Duel), ou
//   - no editor de decks travado na banlist "Minha Coleção" (Editar decks).
// O duelo passa pela sala local normal, então o monitor da campanha valida e paga como sempre.
// Integração comum: Windows (.exe) e Linux (binário nativo pelo Wine).
public partial class Campaign {
    const string EngineName = "EDOPro-campanha";
    const string EngineSession = "campanha-sessao.json";
    readonly Button quickDuelButton = new() { Text = "⚔  Quick Duel" };
    readonly Button deckEditButton = new() { Text = "▦  Editar decks" };
    static readonly Regex BotYear = new(@"^\[(\d{4})\]\s");

    // Painel "Ações rápidas" do dashboard v0.1.x, com os botões do motor na primeira linha.
    Control BuildQuickActions() {
        var actions = DashboardLayout(4, 2);
        foreach (var _ in Enumerable.Range(0, 4)) actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        FixedRows(actions, 50, 50);
        var quickNetwork = new Button { Text = "Rede / equipe" };
        quickNetwork.Click += (_, _) => SelectDashboardPage("network");
        quickDuelButton.Click += async (_, _) => await QuickDuelPreviewV015Async();
        deckEditButton.Click += async (_, _) => { if(UsePersistentV015)OpenPersistentEditorV015();else await OpenDeckEditorAsync(); };
        foreach (var b in new[] { quickDuelButton, deckEditButton, launch, sync, manualSave, advance, quickNetwork })
            EDOTheme.Button(b, b == quickDuelButton);
        launch.Text = "▶ Abrir EDOPro"; manualSave.Text = "Salvar jogo"; sync.Text = "Carregar catálogo";
        dashboardTips.SetToolTip(quickDuelButton, "Abre o EDOPro direto na sala, contra um duelista aleatório da sua época. Você só escolhe o deck.");
        dashboardTips.SetToolTip(deckEditButton, "Abre o editor de decks do EDOPro limitado às cartas da sua coleção.");
        actions.Controls.Add(quickDuelButton, 0, 0); actions.Controls.Add(deckEditButton, 1, 0);
        actions.Controls.Add(launch, 2, 0); actions.Controls.Add(sync, 3, 0);
        actions.Controls.Add(manualSave, 0, 1); actions.Controls.Add(advance, 1, 1);
        actions.SetColumnSpan(advance, 2); actions.Controls.Add(quickNetwork, 3, 1);
        return actions;
    }

    string? FindEngine() {
        if (!Directory.Exists(state.Edo)) return null;
        foreach (var name in new[] { EngineName + ".exe", EngineName }) {
            var path = Path.Combine(state.Edo, name);
            if (File.Exists(path)) return path;
        }
        return null;
    }

    // Nome da banlist (linha "!Nome") de um arquivo gerado pelo Export().
    string BanlistName(string file) {
        var path = Path.Combine(state.Edo, "lflists", file);
        if (!File.Exists(path)) throw new Exception($"Banlist {file} não encontrada. Clique em Carregar catálogo.");
        var line = File.ReadLines(path).FirstOrDefault(l => l.StartsWith('!'));
        return line?[1..].Trim() ?? throw new Exception($"Banlist {file} sem nome.");
    }

    Process StartEngine(JsonObject spec, string message, bool editor = false, bool hidden = false, bool quiet = false) {
        if (loading) throw new Exception("Aguarde o carregamento terminar.");
        if (state.Pending != "") throw new Exception("Há um duelo em andamento. Termine-o antes.");
        var exe = FindEngine() ?? throw new Exception(
            "EDOPro do modo campanha não encontrado na pasta do EDOPro (" + EngineName + ").\n" +
            "No Linux, compile com linux/edopro/compilar-edopro.sh. No Windows, é necessário o EDOPro-campanha.exe compilado com o patch do motor; o EDOPro normal continua disponível.");
        var running = Process.GetProcessesByName(Path.GetFileNameWithoutExtension(exe));
        bool already = running.Length > 0;
        foreach (var proc in running) proc.Dispose();
        if (already) throw new Exception("Feche o EDOPro-campanha anterior antes de iniciar outra sessão.");
        // Limpa a confirmação de uma sessão anterior antes de iniciar o processo.
        var trace = Path.Combine(state.Edo, "campanha-quickduel.log");
        if (File.Exists(trace)) File.Copy(trace, trace + ".previous", true);
        File.WriteAllText(trace, editor ? "Launcher: opening deck editor\n" : "Launcher: opening Quick Duel\n");
        File.WriteAllText(Path.Combine(state.Edo, EngineSession), spec.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
        var psi = new ProcessStartInfo(exe) { WorkingDirectory = state.Edo, UseShellExecute = false };
        if(hidden&&OperatingSystem.IsWindows())psi.WindowStyle=ProcessWindowStyle.Hidden;
        psi.ArgumentList.Add("-campaign");
        psi.ArgumentList.Add(EngineSession);
        var process = Process.Start(psi) ?? throw new Exception("Não foi possível iniciar o motor EDOPro.");
        if(hidden&&OperatingSystem.IsWindows())EngineWindowV015.Hide(process.Id);
        if(!quiet){status.Text = message;Log(message);}
        return process;
    }

    static WireDeck? ReadYdk(string path) {
        var main = new List<int>(); var side = new List<int>(); var target = main;
        foreach (var raw in File.ReadLines(path)) {
            var line = raw.Trim();
            if (line.StartsWith("!side")) { target = side; continue; }
            if (line.StartsWith('#')) { if (line.StartsWith("#main") || line.StartsWith("#extra")) target = main; continue; }
            if (int.TryParse(line, out int id) && id > 0) target.Add(id);
        }
        return main.Count == 0 ? null : new WireDeck(main.ToArray(), side.ToArray());
    }

    void QuickDuel() {
        if (editorSession) throw new Exception("Feche o editor de decks antes de iniciar um duelo.");
        if (pool.Count == 0 || !state.Starter) throw new Exception("Carregue o catálogo e receba o deck inicial antes do Quick Duel.");
        if (loading || state.Pending != "") throw new Exception("Finalize o carregamento ou duelo atual.");
        if (!monitorReady) throw new Exception("Ative o monitor de duelos antes de iniciar o Quick Duel.");
        if (GuestHost() != "") throw new Exception("Para Quick Duel local, limpe o IP de anfitrião em Rede / equipe e reative o monitor.");
        Export(); // atualiza as banlists da era e da coleção
        ExportStarterDeck();
        IdleToken();
        var botsFile = Path.Combine(state.Edo, "WindBot", "bots.json");
        if (!File.Exists(botsFile)) throw new Exception("WindBot/bots.json não encontrado na pasta do EDOPro.");
        var year = Cutoff.Year;
        var bots = (JsonNode.Parse(File.ReadAllText(botsFile))?.AsArray() ?? new JsonArray())
            .Select(b => b?["name"]?.GetValue<string>() ?? "")
            .Where(n => BotYear.Match(n) is { Success: true } m && int.Parse(m.Groups[1].Value) <= year)
            .ToArray();
        if (bots.Length == 0) throw new Exception($"Nenhum duelista [ANO] até {year} instalado no WindBot.");
        var decksDir = Path.Combine(state.Edo, "deck");
        var decks = new List<string>(); var recusados = new List<string>();
        foreach (var file in Directory.Exists(decksDir) ? Directory.GetFiles(decksDir, "*.ydk") : Array.Empty<string>()) {
            string reason;
            try { reason = ValidateWire(ReadYdk(file), true, out _, out _); } catch (Exception e) { reason = e.Message; }
            if (reason == "") decks.Add(Path.GetFileNameWithoutExtension(file));
            else recusados.Add(Path.GetFileNameWithoutExtension(file) + ": " + reason);
        }
        if (decks.Count == 0)
            throw new Exception("Nenhum deck seu é válido com a sua coleção e a época atual.\n" +
                                "Use \"Editar decks\" para montar um com as cartas que você tem.\n\n" +
                                string.Join("\n", recusados.Take(6)));
        var bot = bots[Random.Shared.Next(bots.Length)];
        var spec = new JsonObject {
            ["bot"] = bot,
            ["lflist"] = BanlistName("Campanha-Era.lflist.conf"),
            ["startLP"] = DuelPreferences.NormalizeLP(state.DuelStartLP), ["startHand"] = 5, ["drawCount"] = 1, ["timeLimit"] = 180,
            ["decks"] = new JsonArray(decks.Select(d => (JsonNode)d!).ToArray()),
            ["resultFile"] = "campanha-resultado.json",
            ["exitAfterDuel"] = true,
        };
        int watchedPort = monitor?.Port ?? MonitorPort();
        var sessionMonitor = monitor;
        if(sessionMonitor!=null)while(sessionMonitor.HostSignals.TryDequeue(out _)) { }
        var launchedUtc = DateTime.UtcNow;
        if(UsePersistentV015){SendPersistentV015(spec,false,$"Quick Duel contra {bot} • {DuelPreferences.NormalizeLP(state.DuelStartLP):N0} PV. Escolha seu deck ({decks.Count} válidos).");return;}
        var launched = StartEngine(spec, $"Quick Duel contra {bot} • {DuelPreferences.NormalizeLP(state.DuelStartLP):N0} PV. Escolha seu deck ({decks.Count} válidos) e clique Ready.",hidden:WarmEnabledV015);
        _ = WatchQuickDuelExitAsync(launched, state.Edo, watchedPort, sessionMonitor, launchedUtc, WarmEnabledV015);
    }

    bool editorSession;
    long nextEditorLaunchV0153;
    const int EditorCooldownV0153 = 2500;
    async Task OpenDeckEditorAsync() {
        if (editorSession || quickActiveV015 || manualTransitionV015) return;
        editorSession = true;
        deckEditButton.Enabled = false;
        try {
            if (loading || state.Pending != "") throw new Exception("Finalize o carregamento ou duelo atual.");
            if (pool.Count == 0) throw new Exception("Carregue o catálogo antes de editar decks.");
            var delay = nextEditorLaunchV0153 - Environment.TickCount64;
            if(delay > 0) {
                status.Text = "Aguardando o encerramento completo da sessão anterior…";
                await Task.Delay((int)Math.Min(delay, EditorCooldownV0153));
            }
            if(IsDisposed||Disposing)return;
            if(loading||state.Pending!=""||OtherGameRunningV015())
                throw new Exception("Feche todas as janelas do EDOPro antes de abrir o editor.");
            Export();
            var edo = state.Edo;
            var trace = Path.Combine(edo, "campanha-quickduel.log");
            var list = BanlistName("Campanha-Colecao.lflist.conf");
            if(WarmEnabledV015){
                using var prepared=await TakeWarmEditorV015Async();
                if(prepared!=null){
                    status.Text="Editor pré-carregado exibido com Minha Coleção.";
                    await prepared.WaitForExitAsync();
                    if(!IsDisposed&&!Disposing){status.Text="Editor encerrado. Preparando próxima abertura.";warmFaultV015=false;}
                    return;
                }
            }
            await ReleaseWarmV015Async();
            if(IsDisposed||Disposing)return;
            if(loading||state.Pending!="")throw new Exception("A campanha mudou durante a abertura.");
            Export();list=BanlistName("Campanha-Colecao.lflist.conf");
            for (int attempt = 0; attempt < 2; attempt++) {
                var spec = new JsonObject { ["mode"] = "deckedit", ["lflist"] = list };
                var elapsed = Stopwatch.StartNew();
                using var process = StartEngine(spec, attempt == 0 ? "Abrindo editor de decks com Minha Coleção…" : "O editor fechou antes de abrir. Tentando novamente…", true);
                // O motor HF2 registra esta confirmação assim que a whitelist é aplicada.
                // Não reabrir um editor que chegou a abrir e foi fechado normalmente.
                bool slowNotice = false;
                while (!process.HasExited) {
                    await Task.Delay(200);
                    if(!slowNotice && elapsed.ElapsedMilliseconds >= 30000 && !IsDisposed && !Disposing) {
                        slowNotice = true;
                        status.Text = "Editor ainda iniciando. Verifique se existe uma janela de aviso do EDOPro; feche o motor manualmente se necessário.";
                    }
                    if (IsDisposed || Disposing) return;
                    if (DuelPreferences.EditorConfirmed(ReadEditorTrace(trace))) {
                        status.Text = "Editor aberto com Minha Coleção. Ao sair, o EDOPro fecha normalmente.";
                        await process.WaitForExitAsync();
                        EngineExitV0152.Record(edo,process,"Editor confirmado",elapsed.ElapsedMilliseconds,ReadEditorTrace(trace));
                        ArchiveEditorV0153(trace);
                        if (IsDisposed || Disposing) return;
                        status.Text = process.ExitCode==0?"Editor de decks encerrado.":"Editor encerrou com código "+process.ExitCode+". Consulte campanha-processos.log.";warmFaultV015=false;
                        return;
                    }
                }
                var logText = ReadEditorTrace(trace);
                EngineExitV0152.Record(edo,process,"Editor tentativa "+(attempt+1),elapsed.ElapsedMilliseconds,logText);
                ArchiveEditorV0153(trace);
                if (DuelPreferences.EditorConfirmed(logText)) { status.Text = process.ExitCode==0?"Editor de decks encerrado.":"Editor encerrou com código "+process.ExitCode+". Consulte campanha-processos.log."; return; }
                if (attempt == 0 && DuelPreferences.CanRetryEditor(logText, elapsed.Elapsed.TotalSeconds, process.ExitCode)) {
                    try { File.Copy(trace, Path.Combine(edo, "campanha-editor-primeira-tentativa.log"), true); } catch { }
                    await Task.Delay(EditorCooldownV0153);
                    if (IsDisposed || Disposing) return;
                    if (loading || state.Pending != "" || !string.Equals(edo, state.Edo, StringComparison.OrdinalIgnoreCase)) return;
                    Export(); // lista atualizada antes da única nova tentativa
                    list = BanlistName("Campanha-Colecao.lflist.conf");
                    continue;
                }
                status.Text = process.ExitCode == 0
                    ? "Motor encerrou antes de confirmar o editor. Consulte campanha-processos.log; instale o hotfix do motor."
                    : "Falha do motor: código " + process.ExitCode + " (0x" + unchecked((uint)process.ExitCode).ToString("X8") + "). Consulte campanha-processos.log.";
                return;
            }
        } catch (Exception ex) {
            if (!IsDisposed && !Disposing) status.Text = "Erro ao abrir editor: " + ex.Message;
        } finally {
            nextEditorLaunchV0153 = Environment.TickCount64 + EditorCooldownV0153;
            editorSession = false;warmNextV015=Environment.TickCount64+1200;
            if (!IsDisposed && !Disposing) deckEditButton.Enabled = true;
        }
    }
    static void ArchiveEditorV0153(string trace) {
        try { if(File.Exists(trace)) File.Copy(trace, trace+".last-editor", true); } catch { }
    }
    static string ReadEditorTrace(string path) {
        try { return File.Exists(path) ? File.ReadAllText(path) : ""; }
        catch (IOException) { return ""; }
        catch (UnauthorizedAccessException) { return ""; }
    }
}
