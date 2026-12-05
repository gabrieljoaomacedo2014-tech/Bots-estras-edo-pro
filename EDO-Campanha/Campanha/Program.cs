using System.Text.Json;
using System.Net.Http;
using System.Text;
using System.Drawing;
using System.Windows.Forms;
using System.Globalization;
using System.Security.Cryptography;

static class Program {
    [STAThread] static void Main(string[] args) {
        if(args.Contains("--self-test-v015")){try{Campaign.MusicSelfTestV016();V06Tests.Run();V07Tests.Run();V08Tests.Run();ProtocolObserver.SelfTest();ProtocolObserver.GroupSelfTest();GroupRules.SelfTest();ExpansionRules.SelfTest("historical_expansion.json");ShopSearchV012.SelfTest();V013Tests.Run();DuelPreferences.SelfTest();QuickLobbyExitGuard.SelfTest();EnginePreviewV015.SelfTest();PersistentProtocolV015.SelfTest();File.WriteAllText("resultado-teste-v015.txt","OK: regressão, regras, monitor e requisitos de pré-carga persistente.");}catch(Exception e){File.WriteAllText("resultado-teste-v015.txt",e.ToString());Environment.ExitCode=1;}return;}
        if(args.Contains("--self-test-v014")){try{V06Tests.Run();V07Tests.Run();V08Tests.Run();ProtocolObserver.SelfTest();ProtocolObserver.GroupSelfTest();GroupRules.SelfTest();ExpansionRules.SelfTest("historical_expansion.json");ShopSearchV012.SelfTest();V013Tests.Run();DuelPreferences.SelfTest();QuickLobbyExitGuard.SelfTest();File.WriteAllText("resultado-teste-v014.txt","OK: regressão, regras de PV, recuperação do editor e saída do Host (v2).");}catch(Exception e){File.WriteAllText("resultado-teste-v014.txt",e.ToString());Environment.ExitCode=1;}return;}
        if(args.Contains("--self-test-v013")){try{V06Tests.Run();V07Tests.Run();V08Tests.Run();ProtocolObserver.SelfTest();ProtocolObserver.GroupSelfTest();GroupRules.SelfTest();ExpansionRules.SelfTest("historical_expansion.json");ShopSearchV012.SelfTest();V013Tests.Run();File.WriteAllText("resultado-teste-v013.txt","OK: regressão, probabilidades, pity, fontes e receitas.");}catch(Exception e){File.WriteAllText("resultado-teste-v013.txt",e.ToString());Environment.ExitCode=1;}return;}
        if(args.Contains("--self-test-v012")){try{V06Tests.Run();V07Tests.Run();V08Tests.Run();ProtocolObserver.SelfTest();ProtocolObserver.GroupSelfTest();GroupRules.SelfTest();ExpansionRules.SelfTest("historical_expansion.json");ShopSearchV012.SelfTest();File.WriteAllText("resultado-teste-v012.txt","OK: testes anteriores, catálogo e filtros da loja.");}catch(Exception e){File.WriteAllText("resultado-teste-v012.txt",e.ToString());Environment.ExitCode=1;}return;}
        if(args.Contains("--self-test-v011")){try{V06Tests.Run();V07Tests.Run();V08Tests.Run();ProtocolObserver.SelfTest();ProtocolObserver.GroupSelfTest();GroupRules.SelfTest();ExpansionRules.SelfTest("historical_expansion.json");File.WriteAllText("resultado-teste-v011.txt","OK: testes anteriores e expansão histórica.");}catch(Exception e){File.WriteAllText("resultado-teste-v011.txt",e.ToString());Environment.ExitCode=1;}return;}
        if(args.Contains("--self-test-v09")){try{V06Tests.Run();V07Tests.Run();V08Tests.Run();ProtocolObserver.SelfTest();ProtocolObserver.GroupSelfTest();GroupRules.SelfTest();File.WriteAllText("resultado-teste-v09.txt","OK: testes anteriores, protocolo 1x1 e grupo, equipes, resultado e comprovante.");}catch(Exception e){File.WriteAllText("resultado-teste-v09.txt",e.ToString());Environment.ExitCode=1;}return;}
        if(args.Contains("--self-test-v08")){try{V06Tests.Run();V07Tests.Run();V08Tests.Run();File.WriteAllText("resultado-teste-v08.txt","OK: testes anteriores, produtos históricos e recompensas.");}catch(Exception e){File.WriteAllText("resultado-teste-v08.txt",e.ToString());Environment.ExitCode=1;}return;}
        if(args.Contains("--self-test-v07")){try{V06Tests.Run();V07Tests.Run();File.WriteAllText("resultado-teste-v07.txt","OK: raridades, save, backup, crafting, proteção das 3 cópias, limites, época e leitura CDB.");}catch(Exception e){File.WriteAllText("resultado-teste-v07.txt",e.ToString());Environment.ExitCode=1;}return;}
        if(args.Contains("--self-test")){try{V06Tests.Run();File.WriteAllText("resultado-teste-v06.txt","OK: 5 perfis de raridade, tamanhos, duplicatas, garantia, save e backup.");}catch(Exception e){File.WriteAllText("resultado-teste-v06.txt",e.ToString());Environment.ExitCode=1;}return;}
        using var mutex = new System.Threading.Mutex(true, "Local\\EDOProgressionCampaign", out bool first);
        if (!first) { MessageBox.Show("A campanha já está aberta."); return; }
        ApplicationConfiguration.Initialize();
        try { Application.Run(new Campaign()); }
        catch(Exception e) { MessageBox.Show(e.ToString(), "EDO Campanha"); }
    }
}
public class Card {
    public int Id {get;set;} public string Name {get;set;}=""; public string Type {get;set;}="";
    public List<int> Arts {get;set;}=new();
    public List<string> Sets {get;set;}=new(); public List<CardPrinting> Prints {get;set;}=new();
    public string FirstTcg {get;set;}=""; public string MasterDuelRarity {get;set;}="";
}
public class CatalogCorrection { public string Region {get;set;}=""; public string Date {get;set;}=""; public Card Card {get;set;}=new(); }
public class Stage { public string Date {get;set;}=""; public string Name {get;set;}=""; public int Cost {get;set;} }
public class RewardRule { public string Engine {get;set;}=""; public string DeckHash {get;set;}=""; public int Coins {get;set;} }
public class Economy { public int DefaultWin {get;set;}=100; public int? GroupWin {get;set;} public int BoosterPrice {get;set;}=50; public int CardsPerBooster {get;set;}=5; public List<RewardRule> BotRewards {get;set;}=new(); public List<Stage> Stages {get;set;}=new(); public Dictionary<string,int> ProductPrices {get;set;}=new(); }
public class ShopRule { public string Code {get;set;}=""; public string Kind {get;set;}=""; public int Price {get;set;}=0; public int PackSize {get;set;}=9; public int PacksPerBox {get;set;}=24; public int ExpectedCount {get;set;}=0; public List<string> Cards {get;set;}=new(); public string Date {get;set;}=""; public string Name {get;set;}=""; public string HistoricalId {get;set;}=""; }
public class ShopConfig { public List<string> CoreBoosterCodes {get;set;}=new(); public List<ShopRule> Products {get;set;}=new(); public int DeckPrice {get;set;}=300; public int BoxDiscountPercent {get;set;}=15; }
public class CatalogSnapshot { public int RarityVersion {get;set;} public List<Card> Cards {get;set;}=new(); public List<Product> Products {get;set;}=new(); }
public class Product { public string Name {get;set;}=""; public string Code {get;set;}=""; public string Date {get;set;}=""; public string Image {get;set;}=""; }
public record PackOption(string Name, int Category, Product? Product=null, ShopRule? Rule=null) { public override string ToString()=>Name; }
public class StarterDefinition { public string Name {get;set;}="Starter Deck Yugi"; public List<string> Cards {get;set;}=new(); }
public class SaveData { public Dictionary<string,PityCounter> Pity {get;set;}=new(); public HashSet<string> GroupReceiptIds {get;set;}=new(); public List<GroupGuestEvidence> GroupGuestEvidence {get;set;}=new(); public HashSet<string> Collectibles {get;set;}=new(); public HashSet<string> MuseumRewards {get;set;}=new(); public Dictionary<int,Dictionary<string,int>> OwnedPrints {get;set;}=new();
    public string Cutoff {get;set;}=""; public int Year {get;set;}=2004; public string Region {get;set;}="tcg";
    public int DuelStartLP {get;set;}=8000;
    public int Coins {get;set;}=100; public int Wins {get;set;} public int Losses {get;set;}
    public bool Starter {get;set;} public List<int> StarterIds {get;set;}=new(); public Dictionary<int,int> Owned {get;set;}=new();
    public string Edo {get;set;}=""; public string Pending {get;set;}="";
    public string PendingDeck {get;set;}=""; public int Main {get;set;} public int Extra {get;set;}
    public List<string> History {get;set;}=new();
    public bool AutoVerified {get;set;} public string AutoReason {get;set;}=""; public string AutoOutcome {get;set;}=""; public int AutoHand {get;set;}=5; public List<int> AutoRivalIds {get;set;}=new();
}
public partial class Campaign : Form {
    static readonly string Home=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"EDOProgression");
    readonly string savePath=Path.Combine(Home,"save.json"), pendingPath=Path.Combine(Home,"pending.txt");
    readonly JsonSerializerOptions json=new(){WriteIndented=true};
    SaveData state; List<Card> pool=new(); Dictionary<int,Card> byId=new(); List<Product> products=new(); List<Card> allCards=new(); Dictionary<int,Card> allById=new(); ShopConfig shop=new();
    readonly Button annual=new(){Text="Exportar listas anuais",AutoSize=true};
    readonly string configPath=File.Exists(Path.Combine(Environment.CurrentDirectory,"economia.json"))?Path.Combine(Environment.CurrentDirectory,"economia.json"):Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,"..","..","..","economia.json"));
    Economy economy=new();
    readonly Label eraLabel=new(){AutoSize=true,Margin=new Padding(3,8,3,3)};
    readonly Button advance=new(){Text="Desbloquear próxima etapa",AutoSize=true};
    readonly TextBox search=new(){PlaceholderText="Buscar carta pelo nome ou ID",Dock=DockStyle.Fill};
    readonly CheckBox onlyOwned=new(){Text="Somente possuídas",Checked=true,AutoSize=true};
    readonly PictureBox packPicture=new(){Size=new Size(100,115),SizeMode=PictureBoxSizeMode.Zoom,BackColor=Color.FromArgb(33,40,54)};
    readonly Label packDetails=new(){AutoSize=true,MaximumSize=new Size(270,0)};
    readonly Button settings=new(){Text="Configurar economia",AutoSize=true};
    readonly Button newGame=new(){Text="Nova campanha",AutoSize=true};
    int imageVersion=0;
    DateTime Cutoff=>DateTime.ParseExact(state.Cutoff,"yyyy-MM-dd",CultureInfo.InvariantCulture);
    static DateTime StageDate(Stage st)=>DateTime.ParseExact(st.Date,"yyyy-MM-dd",CultureInfo.InvariantCulture);
    Stage? NextStage()=>economy.Stages.Where(st=>StageDate(st)>Cutoff).OrderBy(StageDate).FirstOrDefault();
    void ReadEconomy(){var path=Path.GetFullPath(configPath);var e=JsonSerializer.Deserialize<Economy>(File.ReadAllText(path),new JsonSerializerOptions{PropertyNameCaseInsensitive=true})??throw new Exception("economia.json inválido");
        if(e.DefaultWin<0||e.GroupWin is <0||e.BoosterPrice<1||e.CardsPerBooster<1||e.CardsPerBooster>20||e.Stages.Count==0||e.Stages.Any(x=>x.Cost<0)||e.BotRewards.Any(x=>x.Coins<0)||e.ProductPrices.Values.Any(x=>x<1))throw new Exception("Preços/recompensas inválidos em economia.json.");
        e.Stages=e.Stages.OrderBy(StageDate).ToList(); if(e.Stages.Select(x=>x.Date).Distinct().Count()!=e.Stages.Count)throw new Exception("Datas repetidas em economia.json.");economy=e;}
    int PackPrice(PackOption? p){if(p?.Product is not Product pr)return economy.BoosterPrice;
        if(p.Rule?.HistoricalId is string h&&h!=""&&p.Category==7)return p.Rule.Price;
        if(economy.ProductPrices.TryGetValue(pr.Code+(p.Category==6?"-BOX":""),out int price))return price;
        int single=economy.ProductPrices.TryGetValue(pr.Code,out int basePrice)?basePrice:p.Rule is ShopRule rule&&rule.Price>0?rule.Price:p.Category==5?shop.DeckPrice:economy.BoosterPrice;
        return p.Category==6?Math.Max(1,(int)((long)single*(p.Rule?.PacksPerBox??24)*(100-shop.BoxDiscountPercent)/100)):single;}
    int PackCount(PackOption? p)=>p?.Category==5?(p.Rule?.ExpectedCount??0):p?.Category==6?(p.Rule?.PackSize??9)*(p.Rule?.PacksPerBox??24):p?.Category==4||p?.Category==7?(p.Rule?.PackSize??9):economy.CardsPerBooster;
    static bool ExtraCard(Card c)=>new[]{"Fusion","Synchro","XYZ","Link"}.Any(x=>c.Type.Contains(x,StringComparison.OrdinalIgnoreCase));
    static bool ValidDate(string? x,out DateTime d)=>DateTime.TryParseExact(x,"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out d)&&d.Year>=2002;
    static string Key(string x)=>new string(x.Where(char.IsLetterOrDigit).Select(char.ToUpperInvariant).ToArray());
    static bool SeparateFormat(string n)=>n.Contains("Speed Duel",StringComparison.OrdinalIgnoreCase)||n.Contains("Rush Duel",StringComparison.OrdinalIgnoreCase)||n.Contains("Duel Links",StringComparison.OrdinalIgnoreCase)||n.Contains("Master Duel",StringComparison.OrdinalIgnoreCase);
    void ReadShop(){pity=PityConfig.Read(Path.Combine(ShopRoot,"pity.json"));shop=JsonSerializer.Deserialize<ShopConfig>(File.ReadAllText(Path.Combine(Path.GetDirectoryName(configPath)!,"produtos.json")),new JsonSerializerOptions{PropertyNameCaseInsensitive=true})??throw new Exception("produtos.json inválido");
        if(shop.DeckPrice<1||shop.BoxDiscountPercent<0||shop.BoxDiscountPercent>90||shop.Products.Any(x=>x.Price<0||x.PackSize<1||x.PackSize>30||x.PacksPerBox<1||x.PacksPerBox>36||x.ExpectedCount<0||x.ExpectedCount>75)||shop.Products.GroupBy(x=>x.Code,StringComparer.OrdinalIgnoreCase).Any(g=>g.Count()>1))throw new Exception("Configuração de produtos inválida.");}
    PackOption? SelectedPack=>pack.SelectedItem as PackOption;
    readonly HttpClient http=new(){Timeout=TimeSpan.FromSeconds(120)};
    readonly HttpClient imagesHttp=new(){Timeout=TimeSpan.FromSeconds(8)};
    readonly Label stats=new(){AutoSize=true}, status=new(){AutoSize=true,MaximumSize=new Size(930,0)};
    readonly ListBox history=new(){Dock=DockStyle.Fill,DrawMode=DrawMode.OwnerDrawFixed,ItemHeight=76,IntegralHeight=false,BorderStyle=BorderStyle.None};
    readonly DataGridView collection=new(){Dock=DockStyle.Fill,VirtualMode=true,ReadOnly=true,AllowUserToAddRows=false,AllowUserToDeleteRows=false,AllowUserToResizeRows=false,RowHeadersVisible=false,SelectionMode=DataGridViewSelectionMode.FullRowSelect,MultiSelect=false};
    readonly System.Windows.Forms.Timer timer=new(){Interval=500};
    readonly ComboBox pack=new(){DropDownStyle=ComboBoxStyle.DropDownList,Width=220};
    readonly Button sync=new(){Text="Carregar catálogo",AutoSize=true};
    readonly Button starter=new(){Text="Receber deck inicial do Yugi",AutoSize=true};
    readonly Button launch=new(){Text="Abrir EDOPro",AutoSize=true};
    readonly Button arm=new(){Text="Reativar monitor automático",AutoSize=true};
    readonly Label monitorStatus=new(){AutoSize=true,ForeColor=Color.FromArgb(238,191,91),Margin=new Padding(3,8,3,3)};
    LocalDuelMonitor? monitor; bool monitorReady; string idleToken=""; DateTime closedAt=DateTime.MinValue;
    readonly Button buy=new(){Text="Abrir booster (100)",AutoSize=true};
    readonly Button export=new(){Text="Exportar listas EDOPro",AutoSize=true};
    readonly Button cancel=new(){Text="Cancelar duelo pendente",AutoSize=true};
    readonly Button folder=new(){Text="Selecionar pasta do EDOPro",AutoSize=true};
    readonly Button view=new(){Text="Abrir pasta do save",AutoSize=true};
    bool loading=false;
    public Campaign(){
        Directory.CreateDirectory(Home);
        bool existing=File.Exists(savePath);
        state=existing?JsonSerializer.Deserialize<SaveData>(File.ReadAllText(savePath))??throw new Exception("Save inválido; não foi substituído."):new();
        lastSaved=JsonSerializer.Serialize(state,json);
        saveStatus.Text=existing?"Save carregado: "+File.GetLastWriteTime(savePath).ToString("dd/MM HH:mm:ss"):"Novo save";
        if(existing&&!File.Exists(savePath+".v013.bak"))File.Copy(savePath,savePath+".v013.bak");
        if(existing&&!File.Exists(savePath+".v06.bak"))File.Copy(savePath,savePath+".v06.bak");
        ReadEconomy();ReadShop();ReadMuseum();ReadLegendary();ScanLegendary();
        if(existing&&!File.Exists(savePath+".v09.bak"))File.Copy(savePath,savePath+".v09.bak");
        if(existing&&!File.Exists(savePath+".v08.bak"))File.Copy(savePath,savePath+".v08.bak");
        if(existing&&!File.Exists(savePath+".v07.bak"))File.Copy(savePath,savePath+".v07.bak");
        if(existing&&!File.Exists(savePath+".v05.bak"))File.Copy(savePath,savePath+".v05.bak");
        if(existing&&!File.Exists(savePath+".v04.bak"))File.Copy(savePath,savePath+".v04.bak");
        if(existing&&!File.Exists(savePath+".v02.bak"))File.Copy(savePath,savePath+".v02.bak");
        if(string.IsNullOrEmpty(state.Cutoff)){
            if(!existing){state.Cutoff=economy.Stages[0].Date;state.Year=Cutoff.Year;}
            else state.Cutoff=$"{state.Year:0000}-12-31";
            Save();
        }
        if(Cutoff<StageDate(economy.Stages[0])){state.Cutoff=economy.Stages[0].Date;state.Year=Cutoff.Year;Log("MIGRAÇÃO: acervo anterior a 2004 liberado, sem cobrança. Coleção e saldo preservados.");Save();}
        if(existing&&!File.Exists(savePath+".v010.bak"))File.Copy(savePath,savePath+".v010.bak");
        BuildDashboard();
        sync.Click+=async (_,_)=>await LoadEra(); advance.Click+=async (_,_)=>await LoadEra(true);
        newGame.Click+=async (_,_)=>{Safe(NewGame);if(!state.Starter&&!loading&&state.Pending=="")await LoadEra();};
        groupNetwork.Click+=(_,_)=>Safe(GroupSettings);groupClaim.Click+=(_,_)=>Safe(ImportGroup);
        museumButton.Click+=(_,_)=>Safe(OpenMuseum);shopButton.Click+=(_,_)=>Safe(OpenShop);forgeButton.Click+=(_,_)=>Safe(OpenForge);manualSave.Click+=(_,_)=>Safe(()=>{Save();status.Text="Save gravado • "+DateTime.Now.ToString("HH:mm:ss");});
        launch.Click+=async (_,_)=>await OpenOriginalPreviewV015Async(); annual.Click+=(_,_)=>Safe(ExportAnnual);
        search.TextChanged+=(_,_)=>RefreshCollection();onlyOwned.CheckedChanged+=(_,_)=>RefreshCollection();
        pack.SelectedIndexChanged+=(_,_)=>RefreshUi();
        settings.Click+=(_,_)=>Safe(()=>System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("notepad.exe", "\""+Path.GetFullPath(configPath)+"\""){UseShellExecute=true})); starter.Click+=async (_,_)=>await LoadEra(); arm.Click+=(_,_)=>Safe(StartMonitor); buy.Click+=(_,_)=>Safe(Buy); export.Click+=(_,_)=>Safe(Export); folder.Click+=(_,_)=>Safe(ChooseFolder); cancel.Click+=(_,_)=>Safe(Cancel);view.Click+=(_,_)=>System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(Home){UseShellExecute=true});
        timer.Tick+=(_,_)=>Safe(AutoTick);timer.Start();
        LoadCached(); FillPacks();
        // Legacy manual pending duels are not eligible for automatic verification.
        if(state.Pending!=""&&!state.AutoVerified&&state.AutoReason==""){Log("Migração: duelo manual pendente arquivado sem prêmio; novo monitor exige o deck real.");state.Pending="";Save();}
        if(state.Pending!=""&&!File.Exists(Path.Combine(Home,state.Pending+".result"))){Log("Duelo anterior sem resultado: encerrado ao reabrir o monitor.");state.Pending="";Save();}
        if(File.Exists(pendingPath))File.Delete(pendingPath);RefreshUi();
        FormClosed+=(_,_)=>{timer.Stop();monitor?.Dispose();try{if(state.Pending==""&&File.Exists(pendingPath))File.Delete(pendingPath);}catch{}};
        status.Text=pool.Count==0?"Clique em Carregar catálogo. Internet na primeira consulta.":rarityVersion==0?"Catálogo antigo: clique em Carregar catálogo para ativar raridades. Duelos continuam disponíveis.":"Catálogo local carregado. Duelos 1x1 e grupos, Best of 1.";
        Shown+=async (_,_)=>{if(pool.Count==0||(!state.Starter&&state.Pending==""))await LoadEra();else{Safe(ExportStarterDeck);AutoExport();}Safe(StartMonitor);if(!IsDisposed&&!Disposing)InitializeWarmV015();};
    }
    void NewGame(){if(editorSession||quickActiveV015)throw new Exception("Feche o editor de decks antes de reiniciar a campanha.");if(loading||state.Pending!="")return;ReadEconomy();if(MessageBox.Show("Iniciar nova campanha TCG com todas as cartas anteriores a 2004 disponíveis? O save atual será arquivado e a coleção ativa começará do zero. Os bots não serão alterados.","Nova campanha",MessageBoxButtons.YesNo,MessageBoxIcon.Warning)!=DialogResult.Yes)return;
        if(File.Exists(savePath))File.Copy(savePath,Path.Combine(Home,"save-arquivado-"+DateTime.Now.ToString("yyyyMMdd-HHmmssfff")+".json"));
        string edo=state.Edo;state=new SaveData{Cutoff=economy.Stages[0].Date,Region="tcg",Edo=edo};state.Year=Cutoff.Year;SetPool(new());LoadCached();Save();FillPacks();RefreshUi();RefreshDuelRules();AutoExport();status.Text="Nova campanha. Preparando deck inicial gratuito do Yugi.";StartMonitor();}
    void Safe(Action a){try{a();}catch(Exception e){RefreshUi();status.Text="Erro: "+e.Message;}}
    readonly Label saveStatus=new(){AutoSize=true,ForeColor=Color.LightGreen};
    string lastSaved="";
    void Save(){string tmp=savePath+".tmp";try{string data=JsonSerializer.Serialize(state,json);
        DurableSave.Write(savePath,data);
        lastSaved=data;saveStatus.Text="Save gravado: "+DateTime.Now.ToString("dd/MM HH:mm:ss");
    }catch(Exception ex){if(lastSaved!=""){state=JsonSerializer.Deserialize<SaveData>(lastSaved)??throw new Exception("Falha ao restaurar estado em memória.");if(allCards.Count>0&&!string.IsNullOrEmpty(state.Cutoff))SetPool(ForDate(Cutoff));}saveStatus.Text="Falha ao gravar save";try{if(File.Exists(tmp))File.Delete(tmp);}catch{}throw new IOException("SAVE NÃO GRAVADO. Alteração revertida; confira espaço e permissões. "+ex.Message,ex);}}
    void Log(string text){state.History.Insert(0,$"{DateTime.Now:dd/MM HH:mm}  {text}");if(state.History.Count>400)state.History.RemoveAt(400);}
    string FullCache=>Path.Combine(Home,"catalogo-v4-tcg-completo.json");
    void ApplyCatalogCorrections(List<Card> cards,string date,string region){
        if(cards.Count==0)return;
        string path=Path.Combine(Path.GetDirectoryName(configPath)!,"catalogo-correcoes.json");
        if(!File.Exists(path))return;
        var corrections=JsonSerializer.Deserialize<List<CatalogCorrection>>(File.ReadAllText(path),new JsonSerializerOptions{PropertyNameCaseInsensitive=true})??new();
        var cutoff=DateTime.ParseExact(date,"yyyy-MM-dd",CultureInfo.InvariantCulture);
        foreach(var fix in corrections){
            if(!fix.Region.Equals(region,StringComparison.OrdinalIgnoreCase)||DateTime.ParseExact(fix.Date,"yyyy-MM-dd",CultureInfo.InvariantCulture)>cutoff)continue;
            var c=fix.Card;if(c.Id<=0||string.IsNullOrWhiteSpace(c.Name)||string.IsNullOrWhiteSpace(c.Type))throw new Exception("Correção de catálogo inválida.");
            var existing=cards.FirstOrDefault(x=>x.Id==c.Id||x.Name.Equals(c.Name,StringComparison.OrdinalIgnoreCase));
            if(existing==null)cards.Add(c);
            else{existing.Sets=existing.Sets.Concat(c.Sets).Distinct(StringComparer.OrdinalIgnoreCase).ToList();existing.Arts=existing.Arts.Concat(c.Arts).Distinct().ToList();}
        }
    }
    void SetPool(List<Card> cards){pool=cards;byId=new();foreach(var c in cards)byId[c.Id]=c;foreach(var c in cards)foreach(var id in c.Arts)byId.TryAdd(id,c);}
    void SetFull(CatalogSnapshot snap){rarityVersion=snap.RarityVersion;allCards=snap.Cards;products=snap.Products;foreach(var c in allCards)RarityV013.Resolve(c);IndexRarityDates();allById=new();foreach(var c in allCards)allById[c.Id]=c;foreach(var c in allCards)foreach(var id in c.Arts)allById.TryAdd(id,c);}
    List<Card> ForDate(DateTime date)=>allCards.Where(c=>Legendary(c.Id)==null&&ValidDate(c.FirstTcg,out var d)&&d<=date&&d<=DateTime.Today).ToList();
    void LoadCached(){if(!File.Exists(FullCache))return;try{var snap=JsonSerializer.Deserialize<CatalogSnapshot>(File.ReadAllText(FullCache))??new();if(snap.Cards.Count<1000||snap.Products.Count<100)throw new Exception("Cache incompleto.");SetFull(snap);SetPool(ForDate(Cutoff));}catch{SetFull(new());SetPool(new());}}
    IEnumerable<Card> ProductCards(Product pr)=>pool.Where(c=>c.Sets.Any(n=>Key(n)==Key(pr.Name)));
    ShopRule? RuleFor(Product pr){var exact=shop.Products.FirstOrDefault(x=>x.Code.Equals(pr.Code,StringComparison.OrdinalIgnoreCase));if(exact!=null&&Key(exact.Name)==Key(pr.Name))return exact;
        if(shop.CoreBoosterCodes.Contains(pr.Code,StringComparer.OrdinalIgnoreCase))return new ShopRule{Code=pr.Code,Kind="booster"};return null;}
    Card[] FixedDeck(Product pr,ShopRule rule,IEnumerable<Card> available){var candidates=available.ToList();Card[] result;
        if(rule.Cards.Count>0){var names=candidates.GroupBy(c=>Key(c.Name)).ToDictionary(g=>g.Key,g=>g.First());var list=new List<Card>();foreach(string n in rule.Cards){if(!names.TryGetValue(Key(n),out var c))return Array.Empty<Card>();list.Add(c);}result=list.ToArray();}
        else result=candidates.Where(c=>c.Sets.Any(n=>Key(n)==Key(pr.Name))).GroupBy(c=>c.Id).Select(g=>g.First()).ToArray();
        int main=result.Count(c=>!ExtraCard(c));return result.Length==rule.ExpectedCount&&main>=20&&main<=60&&result.Length-main<=15&&result.GroupBy(c=>c.Id).All(g=>g.Count()<=3)?result:Array.Empty<Card>();}
    static bool IsBoosterVariant(string name)=>new[]{"Sneak Peek","Premiere","Special Edition","Super Edition","Advance Edition","Deluxe Edition","promotional","participation"," tin","preview","reprint","anniversary"}.Any(marker=>name.Contains(marker,StringComparison.OrdinalIgnoreCase))||name.EndsWith(" Plus",StringComparison.OrdinalIgnoreCase);
    void FillPacks(){RefreshExpansion();var previous=SelectedPack?.Name;var names=new List<PackOption>{new("Booster da era (campanha)",0),new("Monstros (campanha)",1),new("Magias e armadilhas (campanha)",2),new("Extra Deck (campanha)",3)};
        if(state.Region=="tcg"){
            // A code can be shared by the main set, pre-release promos, tins and special editions.
            // Validate real shop products BEFORE grouping, leaving the historical date catalog untouched.
            var eligible=products.Where(pr=>ValidDate(pr.Date,out var dt)&&dt<=Cutoff&&dt<=DateTime.Today&&!SeparateFormat(pr.Name))
                .Select(pr=>(Product:pr,Rule:RuleFor(pr)))
                .Where(x=>x.Rule!=null)
                .Where(x=>x.Rule!.Kind=="deck"?FixedDeck(x.Product,x.Rule!,pool).Length>0:
                    x.Rule!.Kind=="booster"&&!IsBoosterVariant(x.Product.Name)&&CoreAvailable(x.Product))
                .OrderBy(x=>x.Product.Date).ThenBy(x=>x.Product.Name)
                .GroupBy(x=>x.Product.Code,StringComparer.OrdinalIgnoreCase).Select(g=>g.First());
            foreach(var entry in eligible){var pr=entry.Product;var rule=entry.Rule!;
                if(rule.Kind=="deck")names.Add(new("Deck completo | "+pr.Name,5,pr,rule));
                else {names.Add(new("Booster | "+pr.Name,4,pr,rule));names.Add(new("Box | "+pr.Name,6,pr,rule));}}
        }
        names.AddRange(HistoricalOptions());
        pack.BeginUpdate();pack.Items.Clear();pack.Items.AddRange(names.Cast<object>().ToArray());int index=names.FindIndex(x=>x.Name==previous);pack.SelectedIndex=Math.Max(0,index);pack.EndUpdate();}
    void RefreshCollection()=>UpdateCollectionTable();
    void RefreshUi(){stats.Text=$"Era: {state.Region.ToUpperInvariant()} {Cutoff:dd/MM/yyyy}  |  Moedas: {state.Coins}  |  Vitórias: {state.Wins}  |  Derrotas: {state.Losses}  |  Coleção: {state.Owned.Values.Sum()} cartas  |  Pool: {pool.Count} cartas";
        eraLabel.Text=$"{state.Region.ToUpperInvariant()} • até {Cutoff:dd/MM/yyyy}";RefreshCollection();UpdateHistoryFeed();
        bool ready=pool.Count>0&&!loading&&state.Pending=="";groupNetwork.Enabled=!loading&&state.Pending=="";groupClaim.Enabled=ready&&state.GroupGuestEvidence.Count>0;shopButton.Enabled=pool.Count>0&&!loading;forgeButton.Enabled=!loading;museumButton.Enabled=!loading;manualSave.Enabled=!loading;annual.Enabled=!loading&&allCards.Count>0;sync.Enabled=!loading&&(state.Pending==""||pool.Count==0);starter.Enabled=ready&&!state.Starter;arm.Enabled=!loading&&state.Pending=="";launch.Enabled=!loading;buy.Enabled=ready&&state.Starter&&state.Coins>=PackPrice(SelectedPack);buy.Text=$"{(SelectedPack?.Category==5?"Comprar deck":"Abrir")} ({PackPrice(SelectedPack)} moedas)";export.Enabled=ready;cancel.Enabled=state.Pending!=""&&!loading;folder.Enabled=!loading&&state.Pending=="";pack.Enabled=!loading&&state.Pending=="";newGame.Enabled=!loading&&state.Pending=="";
        var next=NextStage();advance.Text=next==null?"Última etapa":"Avançar: "+next.Name+" ("+next.Cost+" moedas)";advance.Enabled=ready&&state.Starter&&next!=null&&state.Coins>=next.Cost;
        var p=SelectedPack;packDetails.Text=$"{PackCount(p)} cartas • {PackPrice(p)} moedas\n"+(p?.Product is Product pr?$"TCG: {pr.Code} • {pr.Date}\n"+(p.Category==5?"Deck completo — conteúdo fixo":p.Category==6?$"{p.Rule!.PacksPerBox} boosters • sorteio de campanha":"Pacote • sorteio de campanha"):"Seleção aleatória da época");
        UpdateDashboard();
    }
    async Task<CatalogSnapshot> DownloadCatalog(){
        // Full snapshot: no date or format filter upstream; early prints can be missed by the date endpoint.
        using var setsDoc=JsonDocument.Parse(await http.GetStringAsync("https://db.ygoprodeck.com/api/v7/cardsets.php"));
        var prods=new List<Product>();
        foreach(var el in setsDoc.RootElement.EnumerateArray()){
            string Get(string k)=>el.TryGetProperty(k,out var v)&&v.ValueKind==JsonValueKind.String?v.GetString()??"":"";
            var pr=new Product{Name=Get("set_name"),Code=Get("set_code"),Date=Get("tcg_date"),Image=Get("set_image")};
            if(pr.Name==""||!ValidDate(pr.Date,out _)||SeparateFormat(pr.Name))continue;
            if(pr.Image==""&&pr.Code.All(char.IsLetterOrDigit))pr.Image=$"https://images.ygoprodeck.com/images/sets/{pr.Code}.jpg";prods.Add(pr);
        }
        foreach(var rule in shop.Products.Where(x=>ValidDate(x.Date,out _)&&x.Name!="")){
            var matches=prods.Where(x=>x.Code.Equals(rule.Code,StringComparison.OrdinalIgnoreCase)&&Key(x.Name)==Key(rule.Name)).ToList();
            if(matches.Count==0)prods.Add(new Product{Code=rule.Code,Name=rule.Name,Date=rule.Date,Image=$"https://images.ygoprodeck.com/images/sets/{rule.Code}.jpg"});
            else foreach(var pr in matches){pr.Date=rule.Date;pr.Name=rule.Name;}}
        if(prods.Count<100)throw new Exception("Catálogo de produtos incompleto; nenhum avanço cobrado.");
        var dates=prods.GroupBy(x=>Key(x.Name)).ToDictionary(g=>g.Key,g=>g.ToArray());
        DateTime? PrintDate(string name,string printing){if(!dates.TryGetValue(Key(name),out var candidates))return null;
            var exact=candidates.Where(x=>x.Code!=""&&printing.StartsWith(x.Code+"-",StringComparison.OrdinalIgnoreCase)).ToArray();
            if(exact.Length>0)candidates=exact;
            var distinct=candidates.Select(x=>DateTime.ParseExact(x.Date,"yyyy-MM-dd",CultureInfo.InvariantCulture)).Distinct().ToArray();
            return distinct.Length==1?distinct[0]:null;}
        status.Text="Baixando catálogo completo TCG/OCG e cruzando datas dos produtos...";
        using var doc=JsonDocument.Parse(await http.GetStringAsync("https://db.ygoprodeck.com/api/v7/cardinfo.php?misc=yes"));var cards=new List<Card>();
        foreach(var el in doc.RootElement.GetProperty("data").EnumerateArray()){
            string t=el.GetProperty("type").GetString()??"";if(t.Contains("Token",StringComparison.OrdinalIgnoreCase)||t.Contains("Skill",StringComparison.OrdinalIgnoreCase)||t.Contains("Rush",StringComparison.OrdinalIgnoreCase))continue;
            var c=new Card{Id=el.GetProperty("id").GetInt32(),Name=el.GetProperty("name").GetString()??"",Type=t};
            if(el.TryGetProperty("misc_info",out var rarityMisc)&&rarityMisc.ValueKind==JsonValueKind.Array&&rarityMisc.GetArrayLength()>0&&rarityMisc[0].TryGetProperty("md_rarity",out var md)&&md.ValueKind==JsonValueKind.String)c.MasterDuelRarity=RarityV013.MasterDuel(md.GetString());
            if(el.TryGetProperty("card_images",out var images))foreach(var im in images.EnumerateArray())c.Arts.Add(im.GetProperty("id").GetInt32());
            DateTime earliest=DateTime.MaxValue;bool normalPrint=false, separatePrint=false;
            if(el.TryGetProperty("card_sets",out var sets))foreach(var set in sets.EnumerateArray())if(set.TryGetProperty("set_name",out var sn)&&sn.ValueKind==JsonValueKind.String){string name=sn.GetString()??"";if(SeparateFormat(name)){separatePrint=true;continue;}normalPrint=true;
                string print=set.TryGetProperty("set_code",out var code)&&code.ValueKind==JsonValueKind.String?code.GetString()??"":"";
                var dt=PrintDate(name,print);if(dt.HasValue&&dt.Value<earliest)earliest=dt.Value;if(dates.ContainsKey(Key(name)))c.Sets.Add(name);
                string rarity=set.TryGetProperty("set_rarity",out var rr)&&rr.ValueKind==JsonValueKind.String?rr.GetString()??"":"";
                if(print!="")c.Prints.Add(new CardPrinting{SetName=name,Code=print,Rarity=rarity});}
            // A valid first TCG date also covers promos/products absent from the set endpoint; never accept 1990 placeholders.
            if((normalPrint||!separatePrint)&&el.TryGetProperty("misc_info",out var misc)&&misc.GetArrayLength()>0&&misc[0].TryGetProperty("tcg_date",out var original)&&original.ValueKind==JsonValueKind.String&&ValidDate(original.GetString(),out var first)&&first<earliest)earliest=first;
            if(earliest!=DateTime.MaxValue)c.FirstTcg=earliest.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture);cards.Add(c);
        }
        // Historical corrections and checked fixed-deck recipes also count as dated print evidence.
        ApplyCatalogCorrections(cards,"2026-12-31","tcg");
        string fixFile=Path.Combine(Path.GetDirectoryName(configPath)!,"catalogo-correcoes.json");
        if(File.Exists(fixFile))foreach(var fix in JsonSerializer.Deserialize<List<CatalogCorrection>>(File.ReadAllText(fixFile))??new())if(fix.Region=="tcg"&&ValidDate(fix.Date,out var fd)){
            var c=cards.FirstOrDefault(x=>x.Id==fix.Card.Id||Key(x.Name)==Key(fix.Card.Name));if(c!=null&&(!ValidDate(c.FirstTcg,out var old)||fd<old))c.FirstTcg=fix.Date;}
        foreach(var rule in shop.Products.Where(x=>x.Kind=="deck"&&x.Cards.Count>0&&ValidDate(x.Date,out _))){
            foreach(var c in cards.Where(c=>rule.Cards.Any(n=>Key(n)==Key(c.Name)))){if(!ValidDate(c.FirstTcg,out var old)||DateTime.ParseExact(rule.Date,"yyyy-MM-dd",CultureInfo.InvariantCulture)<old)c.FirstTcg=rule.Date;if(!c.Sets.Contains(rule.Name,StringComparer.OrdinalIgnoreCase))c.Sets.Add(rule.Name);}}
        cards=cards.Where(c=>ValidDate(c.FirstTcg,out _)).GroupBy(c=>c.Id).Select(g=>g.First()).ToList();
        if(cards.Count<1000)throw new Exception("Catálogo completo inválido ou incompleto; nada foi cobrado.");
        var initialNames=cards.Where(c=>ValidDate(c.FirstTcg,out var dt)&&dt<=new DateTime(2003,12,31)).Select(c=>Key(c.Name)).ToHashSet();
        var absent=ReadStarter().Cards.Where(n=>!initialNames.Contains(Key(n))).ToArray();if(absent.Length>0)throw new Exception("Catálogo inicial incompleto: "+string.Join(", ",absent));
        foreach(var c in cards)RarityV013.Resolve(c);var snap=new CatalogSnapshot{Cards=cards,Products=prods,RarityVersion=2};string tmp=FullCache+".tmp";File.WriteAllText(tmp,JsonSerializer.Serialize(snap));File.Move(tmp,FullCache,true);return snap;
    }
    async Task LoadEra(bool progressing=false){if(editorSession||quickActiveV015){status.Text="Feche o editor ou Quick Duel antes de atualizar a era.";return;}if(loading||(state.Pending!=""&&(progressing||pool.Count>0)))return;try{ReadEconomy();ReadShop();}catch(Exception ex){status.Text=ex.Message;return;}
        var next=progressing?NextStage():null;if(progressing&&(!state.Starter||next==null||state.Coins<next.Cost)){RefreshUi();return;}
        string date=next?.Date??state.Cutoff;if(next!=null&&MessageBox.Show($"Desbloquear {next.Name} por {next.Cost} moedas?", "Avançar",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
        loading=true;RefreshUi();status.Text="Carregando catálogo de cartas...";
        try{if(state.Region!="tcg")throw new Exception("Esta campanha usa exclusivamente TCG.");
            if(allCards.Count==0||(!progressing&&state.Pending==""&&(state.Starter||rarityVersion<2)))SetFull(await DownloadCatalog());
            var cutoff=DateTime.ParseExact(date,"yyyy-MM-dd",CultureInfo.InvariantCulture);var cards=ForDate(cutoff);
            if(cards.Count==0)throw new Exception("Catálogo vazio.");
            var names=cards.Select(c=>Key(c.Name)).ToHashSet();var missing=ReadStarter().Cards.Where(n=>!names.Contains(Key(n))).ToArray();if(missing.Length>0)throw new Exception("Catálogo inicial incompleto: "+string.Join(", ",missing));
            if(next!=null){state.Coins-=next.Cost;state.Cutoff=date;state.Year=Cutoff.Year;Log($"PROGRESSÃO: {next.Name} (-{next.Cost} moedas).");}
            SetPool(cards);Save();FillPacks();AuditRarities();if(!state.Starter&&state.Pending=="")RegisterStarter();else{AutoExport();status.Text="Catálogo TCG carregado. Cartas liberadas: "+pool.Count+". Produtos não classificados não são vendidos.";}
        }catch(Exception e){status.Text="Falha no catálogo: "+e.Message;}finally{loading=false;RefreshUi();}
    }
    void ExportAnnual(){ScanLegendary();if(allCards.Count==0)throw new Exception("Carregue o catálogo.");string dir=Path.Combine(Home,"listas-anuais-v4");Directory.CreateDirectory(dir);
        for(int y=2003;y<=2026;y++){var cards=ForDate(new DateTime(y,12,31));var rows=cards.SelectMany(c=>c.Arts.Append(c.Id).Select(id=>(id,3))).Where(r=>Legendary(r.id)==null).Concat(LegendaryRows(new DateTime(y,12,31),false)).GroupBy(r=>r.Item1).Select(g=>(id:g.Key,limit:g.Max(r=>r.Item2))).OrderBy(r=>r.id);File.WriteAllLines(Path.Combine(dir,$"TCG-{y}.lflist.conf"),new[]{"# Cartas lançadas até o fim do ano; não é banlist histórica oficial",$"!Campanha - TCG até {y}","$whitelist"}.Concat(rows.Select(r=>$"{r.id} {r.limit}")),new UTF8Encoding(false));}
        File.WriteAllLines(Path.Combine(dir,"catalogo-datas.tsv"),new[]{"ID\tNome\tPrimeiro_TCG"}.Concat(allCards.OrderBy(c=>c.FirstTcg).ThenBy(c=>c.Name).Select(c=>$"{c.Id}\t{c.Name}\t{c.FirstTcg}")),new UTF8Encoding(false));
        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(dir){UseShellExecute=true});status.Text="24 listas anuais exportadas (2003 inicial + 2004–2026).";}
    record DeckData(List<int> Main,List<int> Extra,List<int> Side){public IEnumerable<int> All=>Main.Concat(Extra).Concat(Side);}
    static DeckData ReadDeck(string path){var d=new DeckData(new(),new(),new());var dest=d.Main;foreach(string raw in File.ReadLines(path)){string l=raw.Trim();if(l=="#main")dest=d.Main;else if(l=="#extra")dest=d.Extra;else if(l=="!side")dest=d.Side;else if(l.Length>0&&!l.StartsWith("#")&&!l.StartsWith("!")){if(!int.TryParse(l.Split(new[]{' ','\t'},StringSplitOptions.RemoveEmptyEntries)[0],out int id)||id<=0)throw new Exception("ID inválido no deck: "+l);dest.Add(id);}}return d;}
    
    bool Validate(DeckData d,bool owned,string? filename=null){if(d.Main.Count<20||d.Main.Count>60||d.Extra.Count>15||d.Side.Count>15){status.Text="Main Deck: 20–60; Extra e Side: até 15.";return false;}
        var unknown=d.All.Where(id=>EligibleCard(id)==null).Distinct().ToList();if(unknown.Count>0){string Detail(int id)=>DescribeId(id);status.Text="Fora da época: "+string.Join("; ",unknown.Take(4).Select(Detail))+(unknown.Count>4?$" e mais {unknown.Count-4}.":".");MessageBox.Show(string.Join(Environment.NewLine,unknown.Select(Detail)),"Cartas fora da época — "+(filename??"deck"));return false;}
        foreach(var g in d.All.GroupBy(id=>EligibleCard(id)!.Id)){int allowed=AllowedCopies(g.Key,owned);if(g.Count()>allowed){status.Text=$"Cópias insuficientes ou limite excedido: {EligibleCard(g.Key)!.Name} ({g.Count()} no deck, {allowed} permitidas).";return false;}}return true;}
    StarterDefinition ReadStarter(){string path=Path.Combine(Path.GetDirectoryName(configPath)!,"starter.json");
        var def=JsonSerializer.Deserialize<StarterDefinition>(File.ReadAllText(path),new JsonSerializerOptions{PropertyNameCaseInsensitive=true})??throw new Exception("starter.json inválido.");
        if(def.Cards.Count!=40||def.Cards.Any(string.IsNullOrWhiteSpace)||def.Cards.GroupBy(x=>x,StringComparer.OrdinalIgnoreCase).Any(g=>g.Count()>3))throw new Exception("starter.json precisa conter 40 cartas, com até 3 cópias por nome.");return def;}
    void RegisterStarter(){if(state.Starter||pool.Count==0||state.Pending!="")return;
        var def=ReadStarter();var names=pool.GroupBy(c=>Key(c.Name)).ToDictionary(g=>g.Key,g=>g.First());
        var missing=def.Cards.Where(n=>!names.ContainsKey(Key(n))).Distinct().ToArray();if(missing.Length>0){status.Text="Deck inicial não entregue. Cartas ausentes no catálogo: "+string.Join(", ",missing);return;}
        var ids=def.Cards.Select(n=>names[Key(n)].Id).ToList();var d=new DeckData(ids,new(),new());if(!Validate(d,false))return;
        // Check every card before changing the save. The grant is saved before any file export.
        foreach(var g in ids.GroupBy(x=>x))if(state.Owned.GetValueOrDefault(g.Key)+g.Count()>3){status.Text="Coleção anterior sem registro de starter; conflito de cópias. Preserve o save e inicie uma nova campanha se desejar.";return;}
        foreach(int id in ids)state.Owned[id]=state.Owned.GetValueOrDefault(id)+1;state.StarterIds=ids;state.Starter=true;
        Log("PRESENTE INICIAL: "+def.Name+" (40 cartas, grátis).");Save();RefreshUi();AutoExport();ExportStarterDeck();status.Text="Deck inicial do Yugi recebido! 40 cartas grátis. "+(Directory.Exists(state.Edo)?"Deck exportado para EDOPro.":"Selecione a pasta do EDOPro para exportar o deck.");}
    void ExportStarterDeck(){if(state.StarterIds.Count!=40||!Directory.Exists(state.Edo))return;
        string dir=Path.Combine(state.Edo,"deck");Directory.CreateDirectory(dir);
        var lines=new[]{"#created by EDO Campanha","#main"}.Concat(state.StarterIds.Select(id=>id.ToString(CultureInfo.InvariantCulture))).Concat(new[]{"#extra","!side"}).ToArray();
        string file=Path.Combine(dir,"Campanha - Yugi 2002.ydk");
        // Never overwrite a player's edited deck. The alternative filename is also checked.
        for(int i=0;File.Exists(file);i++){if(File.ReadAllLines(file).SequenceEqual(lines))return;file=Path.Combine(dir,$"Campanha - Yugi 2002 (original {i+1}).ydk");}
        File.WriteAllLines(file,lines,new UTF8Encoding(false));}
    string? FindEdoExe(){if(!Directory.Exists(state.Edo))return null;foreach(var name in new[]{"EDOPro.exe","ygoprodll.exe","ygopro.exe"}){string p=Path.Combine(state.Edo,name);if(File.Exists(p))return p;}return null;}
    void LaunchEdo(){if(editorSession)throw new Exception("Feche o editor de decks antes de abrir outra sessão.");if(loading)return;IdleToken();if(FindEdoExe()==null){if(state.Pending!="")throw new Exception("Caminho do EDOPro inválido. Cancele o duelo pendente e selecione a pasta correta.");ChooseFolder();}
        string exe=FindEdoExe()??throw new Exception("Selecione a raiz que contém EDOPro.exe e WindBot.");
        string processName=Path.GetFileNameWithoutExtension(exe);var running=System.Diagnostics.Process.GetProcessesByName(processName);bool already=running.Length>0;foreach(var proc in running)proc.Dispose();
        if(already){status.Text="EDOPro já aberto. Se as listas foram atualizadas, feche e abra novamente antes do próximo duelo.";return;}
        if(pool.Count>0)Export();ExportStarterDeck();
        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(exe){WorkingDirectory=state.Edo,UseShellExecute=true});
        status.Text="EDOPro aberto. Escolha o deck no jogo; validação automática na sala local. Main Deck: 20–60.";}
    int MonitorPort(){
        string custom=Path.Combine(Path.GetDirectoryName(configPath)!,"monitor.json");
        if(File.Exists(custom)){using var doc=JsonDocument.Parse(File.ReadAllText(custom));if(doc.RootElement.TryGetProperty("Port",out var p)&&p.TryGetInt32(out int n)&&n>0&&n<=65535)return n;}
        string path=Path.Combine(state.Edo,"config","system.conf");
        if(File.Exists(path))foreach(string line in File.ReadLines(path)){var kv=line.Split('=',2);if(kv.Length==2&&kv[0].Trim().Equals("serverport",StringComparison.OrdinalIgnoreCase)&&int.TryParse(kv[1].Trim(),out int n)&&n>0&&n<=65535)return n;}
        return 7911;
    }
    void StartMonitor(){if(state.Pending!="")return;monitor?.Dispose();monitorReady=false;idleToken="";closedAt=DateTime.MinValue;
        if(File.Exists(pendingPath))File.Delete(pendingPath);
        monitorStatus.Text="Conectando ao monitor local…";ProtocolObserver.SelfTest();monitor=new LocalDuelMonitor(MonitorPort(),GuestHost());
    }
    void IdleToken(){if(!monitorReady||state.Pending!=""||pool.Count==0||!state.Starter||loading||idleToken!="")return;
        idleToken=Guid.NewGuid().ToString("N");string tmp=pendingPath+".auto.tmp";File.WriteAllText(tmp,idleToken,new UTF8Encoding(false));File.Move(tmp,pendingPath,true);
    }
    string DescribeId(int id)=>LegendaryProblem(id)??(allById.TryGetValue(id,out var c)?$"{c.Name} ({c.FirstTcg})":$"ID {id} (sem dados TCG)");
    string ValidateWire(WireDeck? deck,bool owned,out int main,out int extra){main=extra=0;if(deck==null)return "Deck não capturado.";
        var all=deck.MainExtra.Concat(deck.Side).ToArray();var missing=all.Where(id=>EligibleCard(id)==null).Distinct().ToArray();
        if(missing.Length>0)return "Cartas fora da época ou sem dados: "+string.Join(", ",missing.Take(8).Select(DescribeId))+(missing.Length>8?$" (+{missing.Length-8})":"");
        extra=deck.MainExtra.Count(id=>ExtraCard(EligibleCard(id)!));main=deck.MainExtra.Length-extra;
        if(main<20||main>60||extra>15||deck.Side.Length>15)return $"Tamanho inválido: Main {main} (20–60), Extra {extra} (0–15), Side {deck.Side.Length} (0–15).";
        foreach(var g in all.GroupBy(id=>EligibleCard(id)!.Id)){int allowed=AllowedCopies(g.Key,owned);if(g.Count()>allowed)return $"{EligibleCard(g.Key)!.Name}: {g.Count()} usadas, {allowed} permitidas.";}
        return "";
    }
    void BeginAutomatic(WireStart start){
        ScanLegendary();
        if(state.Pending!=""){CollectResult();if(state.Pending!=""){Log("Duelo anterior encerrado sem resultado verificável.");ClearPending();}}
        closedAt=DateTime.MinValue;if(idleToken==""){status.Text="Duelo sem prêmio: catálogo ou monitor não estava pronto antes da partida.";return;}
        state.Pending=idleToken;idleToken="";state.AutoOutcome="";state.PendingDeck="Deck real enviado pelo EDOPro";state.AutoHand=start.Hand;
        if(start.Group!=null){BeginGroup(start);return;}
        state.AutoRivalIds=start.Rival==null?new():start.Rival.MainExtra.Concat(start.Rival.Side).ToList();
        string playerReason=ValidateWire(start.Player,true,out int main,out int extra);state.Main=main;state.Extra=extra;
        // Keep historical opponent restriction from v0.4. Opponent need not own cards from player's collection.
        string rivalReason=ValidateWire(start.Rival,false,out _,out _);
        state.AutoReason=start.Error!=""?start.Error:playerReason!=""?"Seu deck: "+playerReason:rivalReason!=""?"Adversário: "+rivalReason:"";
        state.AutoVerified=state.AutoReason=="";
        string msg=state.AutoVerified?$"DUELO VÁLIDO • Main {main}, Extra {extra}, Side {start.Player!.Side.Length} • {start.RivalName}":"DUELO SEM PRÊMIO • "+state.AutoReason;
        Log(msg);Save();RefreshUi();status.Text=msg;monitorStatus.Text=state.AutoVerified?"Monitor: duelo validado automaticamente.":"Monitor: duelo não elegível.";
    }
    void Cancel(){if(state.Pending=="")return;if(MessageBox.Show("Cancelar a recompensa pendente?","Campanha",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;ClearPending();status.Text="Duelo cancelado.";}
    void ClearPending(){state.Pending="";state.AutoVerified=false;state.AutoReason="";state.AutoOutcome="";state.AutoRivalIds.Clear();Save();activeGroup=null;activeGroupDeck=null;if(File.Exists(pendingPath))File.Delete(pendingPath);idleToken="";closedAt=DateTime.MinValue;RefreshUi();IdleToken();}
    void AutoTick(){
        if(monitor!=null)while(monitor.Events.TryDequeue(out var ev)){
            if(ev.Kind=="ready"){monitorReady=true;monitorStatus.Text=ev.Message;IdleToken();}
            else if(ev.Kind=="error"){monitorReady=false;monitorStatus.Text="Monitor indisponível: "+ev.Message;status.Text="Instale Npcap e reative o monitor. Sem captura não há prêmio.";if(state.Pending==""&&File.Exists(pendingPath))File.Delete(pendingPath);idleToken="";}
            else if(ev.Kind=="start"&&ev.Start!=null){if(!loading)BeginAutomatic(ev.Start);else{if(File.Exists(pendingPath))File.Delete(pendingPath);idleToken="";status.Text="Duelo iniciado durante carregamento; não elegível.";}}
            else if(ev.Kind=="outcome"&&state.Pending!=""){state.AutoOutcome=ev.Message;Save();if(activeGroup!=null)FinishGroup();}
            else if(ev.Kind=="closed"&&state.Pending!="")closedAt=DateTime.UtcNow;
        }
        if(loading)return;if(activeGroup!=null)FinishGroup();else CollectResult();if(monitor==null&&state.Pending=="")StartMonitor();
        if(state.Pending!=""&&closedAt!=DateTime.MinValue&&DateTime.UtcNow-closedAt>TimeSpan.FromSeconds(10)){Log("Duelo encerrado sem resultado verificável; sem prêmio.");ClearPending();status.Text="Aguardando próxima partida.";}
        // A result with only an idle token means the monitor missed the real deck; never award on the count alone.
        if(state.Pending==""&&idleToken!=""&&File.Exists(Path.Combine(Home,idleToken+".result"))){Log("Sem prêmio: início não capturado. Abra a campanha antes de criar a sala local.");Save();RefreshUi();if(File.Exists(pendingPath))File.Delete(pendingPath);idleToken="";status.Text="Início não capturado; confira a porta do monitor.";}
        IdleToken();
    }
    void CollectResult(){if(state.Pending==""||activeGroup!=null)return;string token=state.Pending;string file=Path.Combine(Home,token+".result");if(!File.Exists(file))return;var l=File.ReadAllLines(file);if(l.Length!=7||l[0]!=token||!new[]{"WIN","LOSS","DRAW"}.Contains(l[1])){Log("Registro inválido; sem prêmio.");ClearPending();return;}
        if(state.AutoVerified&&state.AutoOutcome=="")return; // also require the result from the host stream
        var botIds=l[6].Split(',',StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).ToArray();
        int m=int.Parse(l[4]),e=int.Parse(l[5]);bool countOk=(m==state.Main||m==state.Main-state.AutoHand)&&e==state.Extra;
        bool botMatches=botIds.Length>0&&botIds.OrderBy(x=>x).SequenceEqual(state.AutoRivalIds.OrderBy(x=>x));string msg;
        if(!state.AutoVerified)msg="Sem prêmio: "+state.AutoReason;
        else if(state.AutoOutcome!=l[1])msg="Sem prêmio: resultado do servidor e WindBot divergentes.";
        else if(!botMatches)msg="Sem prêmio: deck adversário do registro difere do capturado.";
        else if(!countOk)msg="Sem prêmio: tamanho do deck real não coincide com o registro do WindBot.";
        else if(l[1]=="WIN"){ReadEconomy();int value=Reward(l[2],botIds);state.Coins=checked(state.Coins+value);state.Wins++;msg=$"VITÓRIA! +{value} moedas.";}
        else if(l[1]=="LOSS"){state.Losses++;msg="Derrota. Sem moedas.";}else msg="Empate. Sem moedas.";
        Log($"{msg} Rival: {l[2]}; ID deck: {DeckHash(botIds)}; turnos: {l[3]}; deck automático: {state.Main}+{state.Extra}");ClearPending();status.Text=msg;monitorStatus.Text=monitorReady?"Monitor ativo • aguardando próxima partida.":"Monitor indisponível.";
    }
    static string DeckHash(IEnumerable<int> ids)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join(",",ids.OrderBy(x=>x))))).ToLowerInvariant()[..16];
    int Reward(string engine,int[] ids){string hash=DeckHash(ids);bool Match(RewardRule x)=>string.IsNullOrWhiteSpace(x.Engine)||x.Engine.Equals(engine,StringComparison.OrdinalIgnoreCase);
        return economy.BotRewards.FirstOrDefault(x=>Match(x)&&!string.IsNullOrWhiteSpace(x.DeckHash)&&x.DeckHash.Equals(hash,StringComparison.OrdinalIgnoreCase))?.Coins??economy.BotRewards.FirstOrDefault(x=>!string.IsNullOrWhiteSpace(x.Engine)&&Match(x)&&string.IsNullOrWhiteSpace(x.DeckHash))?.Coins??economy.DefaultWin;}
    void Buy(){if(SelectedPack is PackOption selected)BuyProduct(selected,this);}
    void BuyProduct(PackOption selected,IWin32Window owner){ReadEconomy();if(editorSession||quickActiveV015)throw new Exception("Feche o editor ou Quick Duel antes de comprar.");if(loading||pool.Count==0||!state.Starter||state.Pending!="")throw new Exception("Finalize o duelo ou carregamento antes de comprar.");
        int price=PackPrice(selected),size=PackCount(selected);if(state.Coins<price)throw new Exception("Moedas insuficientes.");
        string cutoff=state.Cutoff;
        if(MessageBox.Show(owner,$"Comprar {selected.Name} ({size} cartas) por {price} moedas?","Loja",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
        if(loading||state.Pending!=""||state.Cutoff!=cutoff||state.Coins<price||!state.Starter)throw new Exception("O estado da campanha mudou; tente novamente.");
        pity=PityConfig.Read(Path.Combine(ShopRoot,"pity.json"));var stagedPity=CopyPity();var drawn=DrawProduct(selected,stagedPity);if(drawn.Length!=size||size==0)throw new Exception("Produto incompleto; nada foi cobrado.");
        // Stage the complete purchase before committing a single durable save.
        foreach(var g in drawn.GroupBy(x=>x.Card.Id))if((long)state.Owned.GetValueOrDefault(g.Key)+g.Count()>int.MaxValue)throw new Exception("Limite de coleção excedido.");
        state.Pity=stagedPity;state.Coins-=price;foreach(var pull in drawn){int id=pull.Card.Id;state.Owned[id]=state.Owned.GetValueOrDefault(id)+1;if(pull.Rarity!="Sem registro"){if(!state.OwnedPrints.TryGetValue(id,out var counts))state.OwnedPrints[id]=counts=new();string key=RarityV013.InventoryCode(pull)+" | "+pull.Rarity;counts[key]=counts.GetValueOrDefault(key)+1;}}
        if(selected.Category==7&&selected.Rule?.HistoricalId is string itemId&&itemId!="")state.Collectibles.Add(itemId);
        Log($"COMPRA {selected.Name} (-{price}): {drawn.Length} cartas. "+string.Join(" | ",drawn.Select(c=>c.Card.Name+" ["+RarityV013.Label(c)+"]")));Save();RefreshUi();AutoExport();
        if(selected.Category==5)try{ExportPurchasedDeck((IsHistorical(selected)&&(Historical(selected).Kind is "bonusdeck" or "charmdeck" or "starterplus")?drawn.Take(drawn.Length-(Historical(selected).Kind=="starterplus"?10:1)):drawn.AsEnumerable()).Select(x=>x.Card).ToArray(),selected.Product!);}catch(Exception ex){Log("Deck comprado, exportação falhou: "+ex.Message);Save();}
        using(var reveal=new RevealForm(drawn.Select(x=>x.Card).ToArray(),selected.Name,LoadCardImage,drawn.Select(RarityV013.Label).ToArray())){EDOTheme.Dialog(reveal);reveal.ShowDialog(owner);}status.Text=$"Compra salva. {drawn.Length} cartas adicionadas à coleção.";
    }
    void ExportPurchasedDeck(Card[] cards,Product pr){if(!Directory.Exists(state.Edo))return;string dir=Path.Combine(state.Edo,"deck");Directory.CreateDirectory(dir);string name="Campanha - "+new string(pr.Name.Select(c=>Path.GetInvalidFileNameChars().Contains(c)?'_':c).ToArray());string path=Path.Combine(dir,name+".ydk");for(int i=2;File.Exists(path);i++)path=Path.Combine(dir,name+" ("+i+").ydk");File.WriteAllLines(path,new[]{"#created by EDO Campanha","#main"}.Concat(cards.Where(c=>!ExtraCard(c)).Select(c=>c.Id.ToString())).Concat(new[]{"#extra"}).Concat(cards.Where(ExtraCard).Select(c=>c.Id.ToString())).Concat(new[]{"!side"}),new UTF8Encoding(false));}
    async Task<Image?> CachedImage(string kind,string key,string url){try{if(!Uri.TryCreate(url,UriKind.Absolute,out var uri)||uri.Scheme!="https"||uri.Host!="images.ygoprodeck.com")return null;string dir=Path.Combine(Home,"imagens",kind);Directory.CreateDirectory(dir);string file=Path.Combine(dir,Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(key)))+".jpg");
        if(!File.Exists(file)){var bytes=await imagesHttp.GetByteArrayAsync(uri);using(var ms=new MemoryStream(bytes))using(var check=Image.FromStream(ms)){}File.WriteAllBytes(file,bytes);}using var img=Image.FromFile(file);return new Bitmap(img);}catch{return null;}}
    async Task<Image?> LoadCardImage(Card c){try{if(Directory.Exists(state.Edo)){foreach(var baseDir in new[]{"pics"})foreach(var ext in new[]{".jpg",".png"}){string f=Path.Combine(state.Edo,baseDir,c.Id+ext);if(File.Exists(f)){using var im=Image.FromFile(f);return new Bitmap(im);}}}}catch{}
        return await CachedImage("cartas",c.Id.ToString(),$"https://images.ygoprodeck.com/images/cards/{c.Id}.jpg");}
    async Task PreviewPack(){int version=++imageVersion;var selected=SelectedPack;var previous=packPicture.Image;packPicture.Image=null;previous?.Dispose();if(selected==null)return;var im=await LoadProductArt(selected);if(version!=imageVersion||IsDisposed){im?.Dispose();return;}packPicture.Image=im;}
    void AutoExport(){if(!Directory.Exists(state.Edo)||pool.Count==0)return;try{Export();}catch(Exception ex){Log("Não foi possível atualizar listas: "+ex.Message);Save();}}
    void ChooseFolder(){if(editorSession||quickActiveV015)throw new Exception("Encerre a sessão do motor antes de mudar a pasta.");using var dlg=new FolderBrowserDialog{Description="Selecione a pasta raiz ProjectIgnis (contém WindBot e deck)"};if(dlg.ShowDialog()!=DialogResult.OK)return;if(!Directory.Exists(Path.Combine(dlg.SelectedPath,"WindBot")))throw new Exception("Pasta WindBot não encontrada.");state.Edo=dlg.SelectedPath;ScanLegendary();Save();AutoExport();ExportStarterDeck();status.Text="EDOPro: "+state.Edo;StartMonitor();}
    void Export(){ScanLegendary();if(!Directory.Exists(state.Edo))throw new Exception("Selecione a pasta do EDOPro primeiro.");string dir=Path.Combine(state.Edo,"lflists");Directory.CreateDirectory(dir);
        void Write(string file,string name,IEnumerable<(int id,int limit)> rows){var lines=new List<string>{"# EDO Campaign", "!"+name,"$whitelist"};lines.AddRange(rows.GroupBy(x=>x.id).Select(g=>$"{g.Key} {g.Max(x=>x.limit)}"));var target=Path.Combine(dir,file);var content=string.Join(Environment.NewLine,lines)+Environment.NewLine;
            if(File.Exists(target)&&File.ReadAllText(target)==content)return;
            var tmp=target+".tmp";File.WriteAllText(tmp,content,new UTF8Encoding(false));File.Move(tmp,target,true);}
        Write("Campanha-Era.lflist.conf",$"Campanha - Era {state.Region.ToUpper()} {state.Cutoff}",pool.SelectMany(c=>c.Arts.Append(c.Id).Select(id=>(id,3))).Where(r=>Legendary(r.id)==null).Concat(LegendaryRows(Cutoff,false)));
        Write("Campanha-Colecao.lflist.conf","Campanha - Minha Colecao",pool.Where(c=>state.Owned.GetValueOrDefault(c.Id)>0).SelectMany(c=>c.Arts.Append(c.Id).Select(id=>(id,Math.Min(3,state.Owned[c.Id])))).Where(r=>Legendary(r.id)==null).Concat(LegendaryRows(Cutoff,true)));
        Write("Campanha-Possuidas.lflist.conf","Campanha - Possuidas (filtro)",pool.Where(c=>state.Owned.GetValueOrDefault(c.Id)>0).SelectMany(c=>c.Arts.Append(c.Id).Select(id=>(id,3))).Where(r=>Legendary(r.id)==null).Concat(LegendaryRows(Cutoff,true,true)));
        status.Text="Listas exportadas. Reinicie EDOPro se já aberto. Na sala use Campanha - Era; no editor use Minha Colecao ou Possuidas. Nunca use Minha Colecao na sala. Para Legendary, permita cartas de anime na sala. Main Deck: 20–60.";
    }

}

public class RevealForm : Form {
    readonly Card[] cards;readonly string[] rarities;readonly Func<Card,Task<Image?>> load;readonly PictureBox picture=new(){SizeMode=PictureBoxSizeMode.Zoom,Dock=DockStyle.Fill,BackColor=Color.FromArgb(26,33,48)};
    readonly Label name=new(){Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleCenter,Font=new Font("Segoe UI",14,FontStyle.Bold)};
    readonly Button next=new(){Text="Revelar próxima carta",AutoSize=true};readonly Button skip=new(){Text="Mostrar todas / concluir",AutoSize=true};readonly ListBox list=new(){Dock=DockStyle.Fill};int index=0;bool busy=false;readonly Panel cardHost=new(){Dock=DockStyle.Fill};
    public RevealForm(Card[] drawn,string pack,Func<Card,Task<Image?>> loader,string[]? labels=null){cards=drawn;rarities=labels??drawn.Select(_=>"Sem registro").ToArray();load=loader;Text="Abertura • "+pack;Size=new Size(680,620);StartPosition=FormStartPosition.CenterParent;BackColor=Color.FromArgb(22,27,39);ForeColor=Color.FromArgb(238,191,91);
        var layout=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=3,Padding=new Padding(18)};layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,60));layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,40));layout.RowStyles.Add(new RowStyle(SizeType.Percent,100));layout.RowStyles.Add(new RowStyle(SizeType.Absolute,65));layout.RowStyles.Add(new RowStyle(SizeType.Absolute,45));
        cardHost.Controls.Add(picture);layout.Controls.Add(cardHost,0,0);layout.Controls.Add(list,1,0);layout.Controls.Add(name,0,1);layout.SetColumnSpan(name,2);layout.Controls.Add(next,0,2);layout.Controls.Add(skip,1,2);skip.Dock=DockStyle.Fill;skip.Click+=(_,_)=>{if(busy)return;if(index==cards.Length){Close();return;}for(int i=index;i<cards.Length;i++)list.Items.Add(cards[i].Name+" • "+rarities[i]);index=cards.Length;name.Text=$"{cards.Length} cartas recebidas";next.Text="Concluir";skip.Text="Concluir";};Controls.Add(layout);next.Dock=DockStyle.Fill;list.BackColor=Color.FromArgb(33,40,54);list.ForeColor=Color.White;name.Text="Carta 1 de "+cards.Length+" • Clique para revelar";picture.Image=Back();next.Click+=async (_,_)=>await Reveal();FormClosing+=(_,e)=>{if(busy)e.Cancel=true;};}
    static Image Back(){var b=new Bitmap(240,340);using var g=Graphics.FromImage(b);g.Clear(Color.FromArgb(38,28,47));using var pen=new Pen(Color.Goldenrod,5);g.DrawRectangle(pen,8,8,224,324);g.DrawEllipse(pen,45,95,150,150);using var f=new Font("Segoe UI",28,FontStyle.Bold);g.DrawString("?",f,Brushes.Goldenrod,98,138);return b;}
    static Image Placeholder(Card c){var b=new Bitmap(240,340);using var g=Graphics.FromImage(b);g.Clear(Color.FromArgb(42,50,66));using var pen=new Pen(Color.Goldenrod,4);g.DrawRectangle(pen,6,6,228,328);using var f=new Font("Segoe UI",16,FontStyle.Bold);g.DrawString(c.Name,f,Brushes.White,new RectangleF(14,40,210,240));return b;}
    async Task Reveal(){if(busy)return;if(index>=cards.Length){Close();return;}busy=true;next.Enabled=false;var c=cards[index];name.Text="Revelando...";var prev=picture.Image;picture.Image=Back();prev?.Dispose();var artTask=load(c);picture.Dock=DockStyle.None;int w=Math.Max(1,cardHost.ClientSize.Width),h=Math.Max(1,cardHost.ClientSize.Height);try{
        for(int i=10;i>=1;i--){if(IsDisposed)return;int cw=Math.Max(1,w*i/10);picture.SetBounds((w-cw)/2,0,cw,h);await Task.Delay(24);}var art=await artTask??Placeholder(c);if(IsDisposed){art.Dispose();return;}prev=picture.Image;picture.Image=art;prev?.Dispose();
        for(int i=1;i<=10;i++){if(IsDisposed)return;int cw=Math.Max(1,w*i/10);picture.SetBounds((w-cw)/2,0,cw,h);await Task.Delay(24);}picture.Dock=DockStyle.Fill;list.Items.Add(c.Name+" • "+rarities[index]);name.ForeColor=Campaign.RarityColor(rarities[index]);index++;name.Text=$"{index}/{cards.Length} • {c.Name} — {rarities[index-1]}";next.Text=index==cards.Length?"Concluir":"Revelar próxima carta";
        }finally{busy=false;if(!IsDisposed)next.Enabled=true;}}
    protected override void Dispose(bool disposing){if(disposing)picture.Image?.Dispose();base.Dispose(disposing);}
}
