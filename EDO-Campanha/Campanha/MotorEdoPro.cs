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
        quickDuelButton.Click += (_, _) => Safe(QuickDuel);
        deckEditButton.Click += (_, _) => Safe(OpenDeckEditor);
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

    void StartEngine(JsonObject spec, string message) {
        if (loading) throw new Exception("Aguarde o carregamento terminar.");
        if (state.Pending != "") throw new Exception("Há um duelo em andamento. Termine-o antes.");
        var exe = FindEngine() ?? throw new Exception(
            "EDOPro do modo campanha não encontrado na pasta do EDOPro (" + EngineName + ").\n" +
            "No Linux, compile com linux/edopro/compilar-edopro.sh. No Windows, é necessário o EDOPro-campanha.exe compilado com o patch do motor; o EDOPro normal continua disponível.");
        var running = Process.GetProcessesByName(Path.GetFileNameWithoutExtension(exe));
        bool already = running.Length > 0;
        foreach (var proc in running) proc.Dispose();
        if (already) throw new Exception("Feche o EDOPro-campanha anterior antes de iniciar outra sessão.");
        File.WriteAllText(Path.Combine(state.Edo, EngineSession), spec.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
        var psi = new ProcessStartInfo(exe) { WorkingDirectory = state.Edo, UseShellExecute = false };
        psi.ArgumentList.Add("-campaign");
        psi.ArgumentList.Add(EngineSession);
        Process.Start(psi)?.Dispose();
        status.Text = message;
        Log(message);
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
            ["startLP"] = 8000, ["startHand"] = 5, ["drawCount"] = 1, ["timeLimit"] = 180,
            ["decks"] = new JsonArray(decks.Select(d => (JsonNode)d!).ToArray()),
            ["resultFile"] = "campanha-resultado.json",
            ["exitAfterDuel"] = true,
        };
        StartEngine(spec, $"Quick Duel contra {bot}. Escolha seu deck ({decks.Count} válidos) e clique Ready.");
    }

    void OpenDeckEditor() {
        if (pool.Count == 0) throw new Exception("Carregue o catálogo antes de editar decks.");
        Export(); // a banlist "Minha Coleção" passa a refletir a coleção atual
        StartEngine(new JsonObject { ["mode"] = "deckedit", ["lflist"] = BanlistName("Campanha-Colecao.lflist.conf") },
                    "Editor de decks aberto com a sua coleção. Ao sair do editor, o EDOPro fecha.");
    }
}
