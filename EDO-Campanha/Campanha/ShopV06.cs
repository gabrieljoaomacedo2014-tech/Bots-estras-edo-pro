using System.Drawing;
using System.Windows.Forms;
using System.Text.Json;
using System.Text.RegularExpressions;

public class CardPrinting {
    public string SetName {get;set;}="";
    public string Code {get;set;}="";
    public string Rarity {get;set;}=""; public string RaritySource {get;set;}="TCG";
}
public record Pull(Card Card,string Code,string Rarity) { public string Source {get;init;}="TCG"; }
public class RarityProfile {
    public int Commons {get;set;}
    public int Rares {get;set;}
    public string Fallback {get;set;}="Rare";
    public Dictionary<string,double> Odds {get;set;}=new();
    public string Description {get;set;}="";
}
public class RaritySettings {
    public Dictionary<string,RarityProfile> Profiles {get;set;}=new();
    public Dictionary<string,string> Overrides {get;set;}=new();
}
public partial class Campaign {
    int rarityVersion;
    readonly Button shopButton=new(){Text="LOJA",AutoSize=true};
    readonly Button manualSave=new(){Text="Salvar jogo",AutoSize=true};
    string ShopRoot=>Path.GetDirectoryName(Path.GetFullPath(configPath))!;
    public static Color RarityColor(string r)=>r switch {
        "Legendary (Anime)"=>Color.Gold,"Rare"=>Color.LightSkyBlue,"Super Rare"=>Color.MediumPurple,"Ultra Rare"=>Color.Gold,
        "Secret Rare"=>Color.LightCyan,"Ultimate Rare"=>Color.Orange,"Ghost Rare"=>Color.White,
        "Starlight Rare" or "Quarter Century Secret Rare"=>Color.HotPink,_=>Color.Gainsboro};
    string OwnedSummary(int id){if(!state.OwnedPrints.TryGetValue(id,out var counts)||counts.Count==0)return state.Owned.GetValueOrDefault(id)>0?" • sem registro de raridade":"";
        var known=counts.GroupBy(p=>p.Key.Split(" | ").Last()).Select(g=>$"{g.Sum(p=>p.Value)} {g.Key}").ToList();
        int unknown=state.Owned.GetValueOrDefault(id)-counts.Values.Sum();if(unknown>0)known.Add($"{unknown} sem registro");return " • "+string.Join(", ",known);}
    IEnumerable<Pull> Printings(Product pr){
        // Same set name AND prefix. Never borrow a rarity from an unrelated reprint.
        var prefixes=new HashSet<string>(StringComparer.OrdinalIgnoreCase){pr.Code};
        if(pr.Code.Equals("MRL",StringComparison.OrdinalIgnoreCase)||pr.Code.Equals("SRL",StringComparison.OrdinalIgnoreCase)){prefixes.Add("MRL");prefixes.Add("SRL");}
        return ProductCards(pr).SelectMany(c=>c.Prints.Where(p=>Key(p.SetName)==Key(pr.Name)&&prefixes.Any(prefix=>p.Code.StartsWith(prefix+"-",StringComparison.OrdinalIgnoreCase)))
            .Select(p=>RarityV013.From(c,p)))
            .GroupBy(p=>(p.Card.Id,p.Rarity)).Select(g=>g.OrderBy(p=>p.Code,StringComparer.Ordinal).First());
    }
    RarityProfile Profile(Product pr){var cfg=JsonSerializer.Deserialize<RaritySettings>(File.ReadAllText(Path.Combine(ShopRoot,"raridades.json")),new JsonSerializerOptions{PropertyNameCaseInsensitive=true})??throw new Exception("raridades.json inválido.");
        var date=DateTime.ParseExact(pr.Date,"yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture);
        string key=cfg.Overrides.TryGetValue(pr.Code,out var custom)?custom:date<new DateTime(2004,8,1)?"classic":date<new DateTime(2008,9,1)?"gx":date<new DateTime(2016,1,15)?"prefoil":date<new DateTime(2020,4,1)?"foil": "modern";
        if(!cfg.Profiles.TryGetValue(key,out var profile)||profile.Commons<0||profile.Rares<0||profile.Commons+profile.Rares!=8||profile.Odds.Values.Any(v=>!double.IsFinite(v)||v<0||v>1)||profile.Odds.Values.Sum()>1.00000001)throw new Exception("Perfil de raridade inválido: "+key);
        return profile;
    }
    Pull[] FixedPulls(PackOption option){var pr=option.Product!;var cards=FixedDeck(pr,option.Rule!,pool);var prints=Printings(pr).ToLookup(x=>x.Card.Id);
        return cards.Select(c=>{var variants=prints[c.Id].ToArray();return variants.Length==1?variants[0]:new Pull(c,pr.Code,"Sem registro");}).ToArray();}
    IEnumerable<Card> GenericPool(int category)=>category switch {1=>pool.Where(c=>c.Type.Contains("Monster")&&!ExtraCard(c)),2=>pool.Where(c=>c.Type=="Spell Card"||c.Type=="Trap Card"),3=>pool.Where(ExtraCard),_=>pool};
    bool CoreAvailable(Product pr){try{return rarityVersion>0&&RarityDraw.CanPack(Printings(pr).ToArray(),Profile(pr));}catch{return false;}}
    Pull[] DrawProduct(PackOption option,Dictionary<string,PityCounter> staged){
        if(IsHistorical(option))return DrawHistorical(option,staged);
        if(option.Category==5)return FixedPulls(option);
        if(option.Product is not Product pr){var q=GenericPrints(option.Category);int size=PackCount(option);return OpenWithPity(option,1,()=>RarityV013.Generic(q,size,Random.Shared),staged,-1);}
        if(rarityVersion==0)throw new Exception("Atualize o catálogo para importar raridades antes da compra.");
        var prints=Printings(pr).ToArray();var profile=Profile(pr);if(option.Rule?.PackSize!=9)throw new Exception("Este produto exige perfil específico; apenas core boosters de 9 cartas são suportados.");
        int packs=option.Category==6?option.Rule!.PacksPerBox:1;
        return OpenWithPity(option,packs,()=>RarityDraw.Pack(prints,profile,Random.Shared),staged,8);
    }
    string ProductInfo(PackOption p){if(IsHistorical(p))return HistoricalInfo(p);if(p.Category==5)return "Conteúdo fixo • "+PackCount(p)+" cartas";
        if(p.Product==null)return "Produto fictício • raridade de referência TCG da época; MD apenas se ausente";
        if(rarityVersion==0)return "Atualize o catálogo para carregar raridades.";
        var profile=Profile(p.Product);var rarities=Printings(p.Product).Select(x=>RarityV013.Slot(x.Rarity)).ToHashSet();
        string odds=string.Join(" · ",profile.Odds.Where(kv=>rarities.Contains(kv.Key)&&kv.Value>0).Select(kv=>$"{kv.Key}: {kv.Value:P1}"));
        double rest=1-profile.Odds.Where(kv=>rarities.Contains(kv.Key)).Sum(kv=>kv.Value);
        return $"{(p.Category==6?optionBox(p):"9 cartas por pacote")} • {profile.Commons} comuns + {profile.Rares} raras + 1 variável\n{profile.Description}\n{odds}"+(rest>0.00001?$" · {profile.Fallback}: {rest:P1}":"");
        static string optionBox(PackOption x)=>$"{x.Rule!.PacksPerBox} pacotes / {x.Rule.PacksPerBox*x.Rule.PackSize} cartas";
    }
    // One shared source of obtainable cards for the global search and product details.
    Pull[] Obtainable(PackOption p){
        if(IsHistorical(p)){var h=Historical(p);var raw=HistoricalRows(p);
            if(h.Expansion&&h.Kind!="fixed")return ExpansionRules.Possible(h,raw);
            if(h.Kind is "deck" or "fixed")return MuseumRules.Draw(h,raw,new Random(0));
            if(h.Kind=="meal")return raw;
            var allowed=h.Kind=="arsenal"?new[]{"Super Rare","Secret Rare"}:new[]{"Common","Rare","Super Rare","Ultra Rare","Ultimate Rare"};
            return raw.Where(x=>allowed.Contains(RarityV013.Slot(x.Rarity))).ToArray();}
        if(p.Category==5)return FixedPulls(p);
        if(p.Product==null)return GenericPrints(p.Category);
        if(rarityVersion==0)return Array.Empty<Pull>();
        var profile=Profile(p.Product);var prints=Printings(p.Product).ToArray();
        if(!RarityDraw.CanPack(prints,profile))return Array.Empty<Pull>();
        var eligible=RarityDraw.Options(prints,profile).Select(x=>x.Key).ToHashSet();
        if(profile.Commons>0)eligible.Add("Common");if(profile.Rares>0)eligible.Add("Rare");
        return prints.Where(x=>eligible.Contains(RarityV013.Slot(x.Rarity))).ToArray();
    }
    List<string> ProductRows(PackOption p,string text,string filter,Pull[]? cached=null){
        var source=cached??Obtainable(p);
        var matches=source.Where(x=>ShopSearchV012.MatchCard(x,text)&&(filter=="Todas"||ExpansionRules.R(x.Rarity)==ExpansionRules.R(filter)));
        if(p.Category==5&&IsHistorical(p)&&Historical(p).Expansion&&(Historical(p).Kind is "bonusdeck" or "charmdeck" or "starterplus")){
            var h=Historical(p);var fixedRows=ExpansionRules.Deck(h,HistoricalRows(p),false,new Random(0));var keys=fixedRows.Select(x=>(x.Card.Id,x.Code,x.Rarity)).ToHashSet();
            return fixedRows.Where(x=>ShopSearchV012.MatchCard(x,text)&&(filter=="Todas"||ExpansionRules.R(x.Rarity)==ExpansionRules.R(filter))).GroupBy(x=>(x.Card.Id,x.Card.Name,x.Rarity,x.Code)).OrderBy(g=>g.Key.Name).Select(g=>$"{g.Count()}x {g.Key.Name} • {g.Key.Rarity} [{g.Key.Code}]").Concat(matches.Where(x=>!keys.Contains((x.Card.Id,x.Code,x.Rarity))).DistinctBy(x=>(x.Card.Id,x.Code,x.Rarity)).OrderBy(x=>x.Card.Name).Select(x=>$"Bônus possível: {x.Card.Name} • {x.Rarity} [{x.Code}]")).ToList();}
        if(p.Category==5){return matches.GroupBy(x=>(x.Card.Id,x.Card.Name,x.Rarity,x.Code)).OrderBy(g=>g.Key.Name).ThenBy(g=>g.Key.Rarity).Select(g=>$"{g.Count()}x {g.Key.Name} • {g.Key.Rarity} [{g.Key.Code}]").ToList();}
        return matches.DistinctBy(x=>(x.Card.Id,x.Code,x.Rarity)).OrderBy(x=>x.Card.Name).ThenBy(x=>x.Rarity).Select(x=>$"{x.Card.Name} • {RarityV013.Label(x)}"+(x.Code==""?"":$" [{x.Code}]")).ToList();
    }
    void OpenShop(){using var win=new ShopWindow(this);EDOTheme.Dialog(win);win.ShowDialog(this);RefreshUi();}
    // Art overrides take priority. Product photos for boxes and decks never fall back to the booster wrapper.
    Task<JsonDocument>? groupTask;
    readonly Dictionary<int,Task<JsonDocument>> productTasks=new();
    readonly System.Threading.SemaphoreSlim imageGate=new(3);
    readonly HttpClient sealedHttp=new(){Timeout=TimeSpan.FromSeconds(15)};
    async Task<JsonDocument> FetchSealed(string relative){string folder=Path.Combine(Home,"imagens","tcgcsv");Directory.CreateDirectory(folder);string path=Path.Combine(folder,relative.Replace('/','-')+".json");
        if(File.Exists(path)&&File.GetLastWriteTimeUtc(path)>DateTime.UtcNow.AddDays(-30))return JsonDocument.Parse(File.ReadAllText(path));
        try{string text=await sealedHttp.GetStringAsync("https://tcgcsv.com/tcgplayer/2/"+relative);var doc=JsonDocument.Parse(text);if(!doc.RootElement.TryGetProperty("results",out var list)||list.ValueKind!=JsonValueKind.Array){doc.Dispose();throw new Exception("Catálogo de imagens inválido.");}File.WriteAllText(path,text);return doc;}catch{if(File.Exists(path))return JsonDocument.Parse(File.ReadAllText(path));throw;}}
    static string Str(JsonElement e,string key)=>e.TryGetProperty(key,out var p)&&p.ValueKind==JsonValueKind.String?p.GetString()??"":"";
    sealed class ShopWindow:Form {
        readonly Campaign c;readonly FlowLayoutPanel grid=new(){Dock=DockStyle.Fill,AutoScroll=true,WrapContents=true,BackColor=Color.FromArgb(22,27,39)};
        readonly ComboBox kind=new(){DropDownStyle=ComboBoxStyle.DropDownList,Width=170};readonly TextBox search=new(){Width=220,PlaceholderText="Nome ou código do produto"};
        readonly TextBox globalCard=new(){Width=250,PlaceholderText="Encontrar carta (nome, ID ou impressão)"};readonly ComboBox year=new(){DropDownStyle=ComboBoxStyle.DropDownList,Width=115};readonly ComboBox order=new(){DropDownStyle=ComboBoxStyle.DropDownList,Width=150};
        readonly System.Windows.Forms.Timer debounce=new(){Interval=280};readonly Dictionary<PackOption,Pull[]> searchIndex=new();
        readonly Label balance=new(){AutoSize=true}, pageLabel=new(){AutoSize=true}, title=new(){Dock=DockStyle.Fill,Font=new Font("Segoe UI",13,FontStyle.Bold),ForeColor=Color.Gold};
        readonly Label info=new(){Dock=DockStyle.Fill,AutoEllipsis=true};readonly Label pityStatus=new(){Dock=DockStyle.Fill,ForeColor=Color.Gold,AutoEllipsis=true,TextAlign=ContentAlignment.MiddleLeft};readonly Label count=new(){AutoSize=true};readonly TextBox cardSearch=new(){Dock=DockStyle.Fill,PlaceholderText="Buscar carta no produto"};readonly ComboBox rarity=new(){Dock=DockStyle.Fill,DropDownStyle=ComboBoxStyle.DropDownList};readonly ListBox rows=new(){Dock=DockStyle.Fill,HorizontalScrollbar=true,BackColor=Color.FromArgb(33,40,54),ForeColor=Color.White};
        readonly Button buy=new(){Text="Comprar",Dock=DockStyle.Fill};readonly Button prev=new(){Text="◀",AutoSize=true},next=new(){Text="▶",AutoSize=true};readonly System.Windows.Forms.Timer pulse=new(){Interval=500};
        int page,version;PackOption? selected;bool busy;const int PageSize=12;
        public ShopWindow(Campaign parent){c=parent;Text="EDO / LOJA v0.1.3";Size=new Size(1240,820);MinimumSize=new Size(900,650);StartPosition=FormStartPosition.CenterParent;BackColor=Color.FromArgb(22,27,39);ForeColor=Color.White;Font=new Font("Segoe UI",10);
            var root=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=3,Padding=new Padding(14)};root.RowStyles.Add(new RowStyle(SizeType.AutoSize));root.RowStyles.Add(new RowStyle(SizeType.Percent,100));root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            var top=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoSize=true,WrapContents=true};kind.Items.AddRange(ShopSearchV012.Categories.Cast<object>().ToArray());kind.SelectedIndex=0;year.Items.Add("Todos os anos");year.SelectedIndex=0;order.Items.AddRange(new object[]{"Data crescente","Data decrescente","Nome A–Z","Preço crescente","Preço decrescente"});order.SelectedIndex=0;var reload=new Button{Text="Atualizar catálogo",AutoSize=true};var save=new Button{Text="Salvar jogo",AutoSize=true};var photos=new Button{Text="Baixar fotos",AutoSize=true};top.Controls.AddRange(new Control[]{new Label{Text="LOJA DE CARTAS",AutoSize=true,ForeColor=Color.Gold,Font=new Font("Segoe UI",17,FontStyle.Bold)},reload,photos,save,balance});
            var filters=new FlowLayoutPanel{Dock=DockStyle.Top,AutoSize=true,WrapContents=true};var reset=new Button{Text="Limpar filtros",AutoSize=true};
            filters.Controls.AddRange(new Control[]{new Label{Text="Tipo",AutoSize=true,Margin=new Padding(3,8,3,3)},kind,year,order,search,globalCard,reset});
            var header=new TableLayoutPanel{Dock=DockStyle.Fill,AutoSize=true,ColumnCount=1,RowCount=3};header.Controls.Add(top,0,0);header.Controls.Add(filters,0,1);header.Controls.Add(new Label{Text="Busca por carta: lista somente produtos liberados que podem entregar a carta. Decks fechados têm conteúdo fixo, salvo bônus indicados.",AutoSize=true,ForeColor=Color.LightSkyBlue},0,2);root.Controls.Add(header,0,0);
            var split=new SplitContainer{Dock=DockStyle.Fill,Size=new Size(1150,660),SplitterDistance=720,Panel1MinSize=390,Panel2MinSize=330};split.Panel1.Controls.Add(grid);
            var detail=new TableLayoutPanel{Dock=DockStyle.Fill,RowCount=8,ColumnCount=1,Padding=new Padding(8)};foreach(int h in new[]{56,135,30,34,34,26})detail.RowStyles.Add(new RowStyle(SizeType.Absolute,h));detail.RowStyles.Add(new RowStyle(SizeType.Percent,100));detail.RowStyles.Add(new RowStyle(SizeType.Absolute,46));
            detail.Controls.Add(title,0,0);detail.Controls.Add(info,0,1);detail.Controls.Add(pityStatus,0,2);detail.Controls.Add(cardSearch,0,3);detail.Controls.Add(rarity,0,4);detail.Controls.Add(count,0,5);detail.Controls.Add(rows,0,6);detail.Controls.Add(buy,0,7);split.Panel2.Controls.Add(detail);root.Controls.Add(split,0,1);
            var bottom=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoSize=true};var close=new Button{Text="Voltar à campanha",AutoSize=true};bottom.Controls.AddRange(new Control[]{prev,pageLabel,next,close});root.Controls.Add(bottom,0,2);Controls.Add(root);
            foreach(var b in new[]{reload,photos,save,buy,prev,next,close,reset}){b.FlatStyle=FlatStyle.Flat;b.BackColor=Color.FromArgb(47,61,82);b.ForeColor=Color.White;}
            void Queue(){page=0;debounce.Stop();debounce.Start();}
            kind.SelectedIndexChanged+=(_,_)=>Queue();year.SelectedIndexChanged+=(_,_)=>Queue();order.SelectedIndexChanged+=(_,_)=>Queue();search.TextChanged+=(_,_)=>Queue();globalCard.TextChanged+=(_,_)=>Queue();debounce.Tick+=(_,_)=>{debounce.Stop();Populate();};
            reset.Click+=(_,_)=>{kind.SelectedIndex=0;year.SelectedIndex=0;order.SelectedIndex=0;search.Clear();globalCard.Clear();cardSearch.Clear();rarity.SelectedIndex=0;debounce.Stop();page=0;Populate();};prev.Click+=(_,_)=>{page--;Populate();};next.Click+=(_,_)=>{page++;Populate();};cardSearch.TextChanged+=(_,_)=>Rows();rarity.SelectedIndexChanged+=(_,_)=>Rows();close.Click+=(_,_)=>Close();
            reload.Click+=async (_,_)=>{if(busy)return;busy=true;reload.Enabled=false;try{await c.LoadEra();if(!IsDisposed){Reindex();Populate();MessageBox.Show(this,c.status.Text,"Catálogo");}}finally{busy=false;if(!IsDisposed){reload.Enabled=true;UpdateBalance();}}};
            photos.Click+=async (_,_)=>{if(busy)return;busy=true;photos.Enabled=false;reload.Enabled=false;try{var options=c.pack.Items.Cast<PackOption>().ToArray();c.missingPhotos.Clear();var missing=new List<string>();int done=0;foreach(var opt in options){photos.Text=$"Fotos {++done}/{options.Length}";using var im=await c.LoadProductArt(opt);if(im==null)missing.Add(opt.Name+" | arquivo: "+(opt.Product==null?"campanha-"+opt.Category:opt.Category==7?opt.Rule!.HistoricalId:opt.Product.Code+(opt.Category==6?"-BOX":""))+".jpg");}string report=Path.Combine(Home,"fotos-pendentes.txt");File.WriteAllLines(report,missing);Populate();MessageBox.Show(this,$"Fotos disponíveis: {options.Length-missing.Count}/{options.Length}.\nPendentes: {missing.Count}\nRelatório: {report}","Fotos reais");}catch(Exception ex){MessageBox.Show(this,ex.Message,"Fotos");}finally{busy=false;photos.Enabled=true;reload.Enabled=true;photos.Text="Baixar fotos";UpdateBalance();}};
            save.Click+=(_,_)=>{try{c.Save();MessageBox.Show(this,"Save gravado • "+DateTime.Now.ToString("HH:mm:ss"));}catch(Exception ex){MessageBox.Show(this,ex.Message);}};
            buy.Click+=(_,_)=>{if(selected==null||busy)return;busy=true;try{c.BuyProduct(selected,this);}catch(Exception ex){MessageBox.Show(this,ex.Message,"Compra");}finally{busy=false;UpdateBalance();}};
            pulse.Tick+=(_,_)=>UpdateBalance();pulse.Start();FormClosing+=(_,e)=>{if(busy)e.Cancel=true;};Reindex();Populate();}
        void UpdateBalance(){if(IsDisposed)return;balance.Text=$"Moedas: {c.state.Coins:N0}";pityStatus.Text=selected==null?"":c.PityInfo(selected,RowsFor(selected));buy.Enabled=!busy&&selected!=null&&!c.loading&&c.state.Pending==""&&c.state.Starter&&c.state.Coins>=c.PackPrice(selected)&&(selected.Product==null||selected.Category==5||c.rarityVersion>0)&&RowsFor(selected).Length>0;}
        Pull[] RowsFor(PackOption p){if(searchIndex.TryGetValue(p,out var cached))return cached;try{return searchIndex[p]=c.Obtainable(p);}catch{return searchIndex[p]=Array.Empty<Pull>();}}
        void Reindex(){searchIndex.Clear();string selectedYear=year.SelectedItem?.ToString()??"";year.Items.Clear();year.Items.Add("Todos os anos");foreach(var y in c.pack.Items.Cast<PackOption>().Select(p=>p.Product?.Date).Where(d=>d!=null&&d.Length>=4).Select(d=>d![..4]).Distinct().OrderByDescending(d=>d))year.Items.Add(y);year.SelectedIndex=Math.Max(0,year.Items.IndexOf(selectedYear));debounce.Stop();}
        IEnumerable<PackOption> Filtered(){var query=globalCard.Text.Trim();string chosenYear=year.SelectedItem?.ToString()??"";
            var items=c.pack.Items.Cast<PackOption>().Where(p=>ShopSearchV012.MatchProduct(p,search.Text)&&ShopSearchV012.MatchCategory(p,kind.SelectedIndex)&&(year.SelectedIndex<=0||p.Product?.Date.StartsWith(chosenYear+"-",StringComparison.Ordinal)==true)&&(query==""||RowsFor(p).Any(x=>ShopSearchV012.MatchCard(x,query))));
            return order.SelectedIndex switch{1=>items.OrderByDescending(p=>p.Product?.Date??"").ThenBy(p=>p.Name),2=>items.OrderBy(p=>p.Name),3=>items.OrderBy(c.PackPrice).ThenBy(p=>p.Name),4=>items.OrderByDescending(c.PackPrice).ThenBy(p=>p.Name),_=>items.OrderBy(p=>p.Product?.Date??"").ThenBy(p=>p.Name)};}
        void ClearTiles(){foreach(Control item in grid.Controls.Cast<Control>().ToArray()){if(item is Panel panel)foreach(var pic in panel.Controls.OfType<PictureBox>())pic.Image?.Dispose();item.Dispose();}grid.Controls.Clear();}
        void Populate(){if(IsDisposed)return;int v=++version;var data=Filtered().ToArray();int pages=Math.Max(1,(data.Length+PageSize-1)/PageSize);page=Math.Clamp(page,0,pages-1);ClearTiles();pageLabel.Text=$"Página {page+1}/{pages} • {data.Length} produtos"+(data.Length==0?" • Nenhum resultado; altere os filtros.":"");prev.Enabled=page>0;next.Enabled=page+1<pages;
            var visible=data.Skip(page*PageSize).Take(PageSize).ToArray();foreach(var p in visible){var tile=new Panel{Width=150,Height=212,Margin=new Padding(7),BackColor=Color.FromArgb(36,45,61),Cursor=Cursors.Hand};var pic=new PictureBox{Bounds=new Rectangle(8,6,134,128),SizeMode=PictureBoxSizeMode.Zoom,Image=Placeholder(p)};var caption=new Label{Bounds=new Rectangle(5,138,140,48),Text=p.Name,TextAlign=ContentAlignment.MiddleCenter,ForeColor=Color.White};var price=new Label{Bounds=new Rectangle(5,187,140,22),Text=c.PackPrice(p)+" moedas",ForeColor=Color.Gold,TextAlign=ContentAlignment.MiddleCenter};tile.Controls.AddRange(new Control[]{pic,caption,price});foreach(var ctl in new Control[]{tile,pic,caption,price})ctl.Click+=(_,_)=>Select(p);grid.Controls.Add(tile);_ = FillArt(p,pic,v);}
            Select(visible.FirstOrDefault(p=>p==selected)??visible.FirstOrDefault());}
        static Bitmap Placeholder(PackOption p){var b=new Bitmap(150,145);using var g=Graphics.FromImage(b);g.Clear(Color.FromArgb(29,39,54));using var pen=new Pen(Color.FromArgb(190,156,75),2);if(p.Category==6){g.DrawRectangle(pen,25,33,100,65);g.DrawLine(pen,25,33,42,17);g.DrawLine(pen,42,17,137,17);g.DrawLine(pen,137,17,125,33);g.DrawLine(pen,137,17,137,83);g.DrawLine(pen,137,83,125,98);}else{g.DrawRectangle(pen,42,10,66,104);}using var head=new Font("Segoe UI",9,FontStyle.Bold);using var body=new Font("Segoe UI",7.4f,FontStyle.Regular);string kind=p.Category==6?"BOX":p.Category==5?"DECK":p.Category==7?"PROMO":"BOOSTER";g.DrawString(kind,head,Brushes.Goldenrod,new RectangleF(0,10,150,20),new StringFormat{Alignment=StringAlignment.Center});string code=p.Product?.Code??p.Rule?.Code??"CAMPANHA";g.DrawString("Foto pendente · "+code,body,Brushes.Gainsboro,new RectangleF(10,110,130,12),new StringFormat{Alignment=StringAlignment.Center});string title=p.Name.Replace("Booster | ","").Replace("Box | ","").Replace("Deck completo | ","").Replace("Colecionável | ","");g.DrawString(title,body,Brushes.White,new RectangleF(10,122,130,18),new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center});return b;}
        async Task FillArt(PackOption p,PictureBox pic,int v){var im=await c.LoadProductArt(p);if(im==null)return;if(IsDisposed||pic.IsDisposed||v!=version){im.Dispose();return;}var old=pic.Image;pic.Image=im;old?.Dispose();}
        void Select(PackOption? p){selected=p;title.Text=p?.Name??"Nenhum produto encontrado";info.Text="";rarity.Items.Clear();rarity.Items.Add("Todas");if(p!=null){try{info.Text=$"{c.PackPrice(p)} moedas • {c.PackCount(p)} cartas\n"+c.ProductInfo(p);foreach(var r in RowsFor(p).Select(x=>x.Rarity).Distinct().OrderBy(x=>x))rarity.Items.Add(r);}catch(Exception ex){info.Text=ex.Message;}}rarity.SelectedIndex=0;cardSearch.Text=globalCard.Text.Trim();Rows();UpdateBalance();}
        void Rows(){rows.BeginUpdate();try{rows.Items.Clear();if(selected!=null){var list=c.ProductRows(selected,cardSearch.Text.Trim(),rarity.SelectedItem as string??"Todas",RowsFor(selected));rows.Items.AddRange(list.Cast<object>().ToArray());}count.Text=rows.Items.Count+" entradas";}catch(Exception ex){count.Text="Falha no catálogo";rows.Items.Add(ex.Message);}finally{rows.EndUpdate();}}
        protected override void Dispose(bool disposing){if(disposing){pulse.Stop();pulse.Dispose();debounce.Stop();debounce.Dispose();searchIndex.Clear();ClearTiles();}base.Dispose(disposing);}
    }
}

public static class RarityDraw {
    static bool Is(Pull p,string slot)=>RarityV013.Slot(p.Rarity)==slot;
    static bool CanFill(HashSet<int> common,HashSet<int> rare,int c,int r)=>common.Count>=c&&rare.Count>=r&&common.Union(rare).Count()>=c+r;
    static bool CanExclude(int id,HashSet<int> common,HashSet<int> rare,int union,int c,int r)=>common.Count-(common.Contains(id)?1:0)>=c&&rare.Count-(rare.Contains(id)?1:0)>=r&&union-(common.Contains(id)||rare.Contains(id)?1:0)>=c+r;
    static bool CanAfter(Pull special,HashSet<int> common,HashSet<int> rare,RarityProfile profile){
        return CanExclude(special.Card.Id,common,rare,common.Union(rare).Count(),profile.Commons,profile.Rares);}
    public static KeyValuePair<string,double>[] Options(Pull[] pool,RarityProfile profile){
        var common=pool.Where(p=>Is(p,"Common")).Select(p=>p.Card.Id).ToHashSet();var rare=pool.Where(p=>Is(p,"Rare")).Select(p=>p.Card.Id).ToHashSet();
        var opts=profile.Odds.Where(kv=>kv.Value>0&&pool.Any(p=>Is(p,kv.Key))).ToList();
        // Absent rarity may legitimately not exist in a set. A present but impossible slot is an error, not hidden fallback.
        double rest=Math.Max(0,1-opts.Sum(x=>x.Value));if(rest>0.00000001)opts.Add(new(profile.Fallback,rest));
        if(opts.Count==0||opts.Any(o=>!pool.Any(p=>Is(p,o.Key)&&CanAfter(p,common,rare,profile))))return Array.Empty<KeyValuePair<string,double>>();return opts.ToArray();}
    public static bool CanPack(Pull[] pool,RarityProfile profile)=>Options(pool,profile).Length>0;
    public static Pull[] Pack(Pull[] pool,RarityProfile profile,Random rng){
        var odds=Options(pool,profile);if(odds.Length==0)throw new Exception("Pool incompleto para receita; atualize o catálogo. Nada foi cobrado.");
        double roll=rng.NextDouble()*odds.Sum(x=>x.Value);string slot=odds[^1].Key;foreach(var kv in odds){roll-=kv.Value;if(roll<0){slot=kv.Key;break;}}
        var common=pool.Where(p=>Is(p,"Common")).Select(p=>p.Card.Id).ToHashSet();var rare=pool.Where(p=>Is(p,"Rare")).Select(p=>p.Card.Id).ToHashSet();
        var special=RarityV013.Weighted(pool.Where(p=>Is(p,slot)&&CanAfter(p,common,rare,profile)).ToArray(),rng);
        var used=new HashSet<int>{special.Card.Id};common.Remove(special.Card.Id);rare.Remove(special.Card.Id);
        var result=new List<Pull>();int c=profile.Commons,r=profile.Rares;
        void Pick(string target){int nc=c-(target=="Common"?1:0),nr=r-(target=="Rare"?1:0);
            int union=common.Union(rare).Count();bool Feasible(Pull p)=>CanExclude(p.Card.Id,common,rare,union,nc,nr);
            var pick=RarityV013.Weighted(pool.Where(p=>Is(p,target)&&!used.Contains(p.Card.Id)&&Feasible(p)).ToArray(),rng);used.Add(pick.Card.Id);common.Remove(pick.Card.Id);rare.Remove(pick.Card.Id);result.Add(pick);c=nc;r=nr;}
        while(c>0)Pick("Common");while(r>0)Pick("Rare");result.Add(special);return result.ToArray();
    }
}
