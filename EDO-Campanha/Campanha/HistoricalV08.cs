using System.Drawing;
using System.Windows.Forms;
using System.Text.Json;

public sealed class HistoricalProduct {
    public string Id {get;set;}=""; public string Name {get;set;}=""; public string Title {get;set;}=""; public string Code {get;set;}=""; public string Date {get;set;}=""; public string Kind {get;set;}=""; public string Group {get;set;}=""; public string Image {get;set;}="";
    public Dictionary<string,int> ExtraCopies {get;set;}=new();
    public bool Expansion {get;set;} public string Bonus {get;set;}=""; public int Count {get;set;} public int PoolSize {get;set;} public int Price {get;set;} public int Boxes {get;set;}
}
public sealed class MuseumGroup {public string Id {get;set;}="";public string Name {get;set;}="";public int RewardId {get;set;}}
public sealed class HistoricalConfig {public List<HistoricalProduct> Products {get;set;}=new();public List<MuseumGroup> Groups {get;set;}=new();}
public static class MuseumRules {
    public static HistoricalConfig Read(string path){var c=JsonSerializer.Deserialize<HistoricalConfig>(File.ReadAllText(path))??throw new Exception("historical_shop.json inválido");
        if(c.Groups.Any(g=>string.IsNullOrWhiteSpace(g.Id)||g.RewardId<0)||c.Groups.Select(g=>g.Id).Distinct().Count()!=c.Groups.Count||c.Groups.Where(g=>g.RewardId>0).Select(g=>g.RewardId).Distinct().Count()!=c.Groups.Count(g=>g.RewardId>0)||c.Products.Select(p=>p.Id).Distinct().Count()!=c.Products.Count||c.Products.Any(p=>string.IsNullOrEmpty(p.Id)||p.Id.Any(ch=>!char.IsAsciiLetterOrDigit(ch)&&ch!='-')||string.IsNullOrWhiteSpace(p.Name)||string.IsNullOrWhiteSpace(p.Code)||!DateTime.TryParseExact(p.Date,"yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture,System.Globalization.DateTimeStyles.None,out _)||p.Count<1||p.Count>75||p.Price<1||p.Boxes<0||p.Boxes>36||!new[]{"deck","fixed","meal","duelist","arsenal"}.Contains(p.Kind)||(p.Group!=""&&!c.Groups.Any(g=>g.Id==p.Group))))throw new Exception("Configuração histórica inválida.");return c;}
    public static bool Complete(SaveData s,HistoricalConfig cfg,MuseumGroup g){var items=cfg.Products.Where(p=>p.Group==g.Id).ToArray();return items.Length>0&&items.All(p=>s.Collectibles.Contains(p.Id));}
    public static SaveData Claim(SaveData old,HistoricalConfig cfg,MuseumGroup g,LegendaryDefinition d,DateTime cutoff,bool installed){
        if(!old.Starter||old.Pending!=""||!Complete(old,cfg,g)||old.MuseumRewards.Contains(g.Id)||g.RewardId!=d.Id||d.Source!="museum"||!installed||!LegendaryRules.Unlocked(d,cutoff)||old.Owned.GetValueOrDefault(d.Id)>=d.MaxCopies)throw new Exception("Recompensa indisponível ou já resgatada.");
        var s=JsonSerializer.Deserialize<SaveData>(JsonSerializer.Serialize(old))!;s.MuseumRewards.Add(g.Id);s.Owned[d.Id]=s.Owned.GetValueOrDefault(d.Id)+1;if(!s.OwnedPrints.TryGetValue(d.Id,out var prints))s.OwnedPrints[d.Id]=prints=new();string key="MUSEU | "+LegendaryRules.LegendaryRarity;prints[key]=prints.GetValueOrDefault(key)+1;return s;
    }
    public static Pull[] Draw(HistoricalProduct h,Pull[] source,Random rng){
        var all=source.GroupBy(p=>p.Card.Id).Select(g=>g.First()).ToArray();if(h.PoolSize>0&&all.Length!=h.PoolSize)throw new Exception("Pool histórico incompleto; nada foi cobrado.");
        if(h.Kind=="fixed"||h.Kind=="deck"){var fixedCards=all.ToList();foreach(var extra in h.ExtraCopies){var match=all.Where(p=>p.Card.Name.Equals(extra.Key,StringComparison.OrdinalIgnoreCase)).ToArray();if(match.Length!=1||extra.Value<1||extra.Value>2)throw new Exception("Cópias fixas incompletas.");for(int i=0;i<extra.Value;i++)fixedCards.Add(match[0]);}if(fixedCards.Count!=h.Count)throw new Exception("Conteúdo fixo incompleto.");return fixedCards.ToArray();}
        var chosen=new List<Pull>();var used=new HashSet<int>();
        void Pick(string? rarity){var choices=source.Where(p=>!used.Contains(p.Card.Id)&&(rarity==null||RarityV013.Slot(p.Rarity)==rarity)).GroupBy(p=>p.Card.Id).Select(g=>g.First()).ToArray();if(choices.Length==0)throw new Exception("Pool incompleto para "+rarity+"; nada foi cobrado.");var x=RarityV013.Weighted(choices,rng);chosen.Add(x);used.Add(x.Card.Id);}
        if(h.Kind=="arsenal"){Pick("Secret Rare");for(int i=0;i<4;i++)Pick("Super Rare");}
        else if(h.Kind=="duelist"){double roll=rng.NextDouble();string rare="Common";foreach(var (r,chance) in new[]{("Ultimate Rare",.04),("Ultra Rare",.08),("Super Rare",.20)}){if(!source.Any(p=>p.Rarity==r))continue;roll-=chance;if(roll<0){rare=r;break;}}Pick(rare);Pick("Rare");for(int i=0;i<3;i++)Pick("Common");}
        else if(h.Kind=="meal"){for(int i=0;i<h.Count;i++)Pick(null);}
        else throw new Exception("Formato histórico não suportado.");
        return chosen.ToArray();
    }
}
public partial class Campaign {
    readonly Button museumButton=new(){Text="COLECIONÁVEIS",AutoSize=true};
    HistoricalConfig historical=new();
    void ReadMuseum(){historical=MuseumRules.Read(Path.Combine(ShopRoot,"historical_shop.json"));ReadExpansion();}
    bool IsHistorical(PackOption p)=>p.Rule?.HistoricalId is string id&&id!="";
    HistoricalProduct Historical(PackOption p)=>historical.Products.Single(x=>x.Id==p.Rule!.HistoricalId);
    Product HistoricalProductOf(HistoricalProduct h)=>products.FirstOrDefault(p=>Key(p.Name)==Key(h.Name)&&p.Code.Equals(h.Code,StringComparison.OrdinalIgnoreCase)&&p.Date==h.Date)??new Product{Name=h.Name,Code=h.Code,Date=h.Date,Image=$"https://images.ygoprodeck.com/images/sets/{h.Code}.jpg"};
    Pull[] HistoricalRows(PackOption option){var h=Historical(option);return h.Expansion?ExpansionRows(h):Printings(option.Product!).ToArray();}
    IEnumerable<PackOption> HistoricalOptions(){if(state.Region!="tcg"||rarityVersion==0)yield break;
        foreach(var h in historical.Products.OrderBy(x=>x.Date).ThenBy(x=>x.Title)){
            if(!ValidDate(h.Date,out var date)||date>Cutoff||date>DateTime.Today)continue;var pr=HistoricalProductOf(h);
            if(h.Expansion&&h.Kind!="fixed"){
                var rows=ExpansionRows(h);if(!ExpansionAvailable(h,rows))continue;
                var er=new ShopRule{Code=h.Code,Kind=h.Kind,Price=h.Price,HistoricalId=h.Id,PackSize=h.Count,ExpectedCount=h.Count,PacksPerBox=Math.Max(1,h.Boxes)};
                if(ExpansionRules.FixedKind(h.Kind))yield return new PackOption("Deck completo | "+h.Title,5,pr,er);
                else if(h.Kind.StartsWith("tin"))yield return new PackOption("Tin | "+h.Title,7,pr,er);
                else{yield return new PackOption("Booster | "+h.Title,4,pr,er);if(h.Boxes>0)yield return new PackOption("Box | "+h.Title,6,pr,er);}continue;}
            var prints=h.Expansion?ExpansionRows(h):Printings(pr).ToArray();int n=prints.Select(x=>x.Card.Id).Distinct().Count();
            if(n<h.Count-h.ExtraCopies.Values.Sum()||h.PoolSize>0&&n!=h.PoolSize)continue;
            var rule=new ShopRule{Code=h.Code,Kind=h.Kind,Price=h.Price,HistoricalId=h.Id,PackSize=h.Count,ExpectedCount=h.Count,PacksPerBox=Math.Max(1,h.Boxes)};
            if(h.Kind=="deck"){Pull[] deck;try{deck=MuseumRules.Draw(h,prints,new Random(0));}catch{continue;}int main=deck.Count(x=>!ExtraCard(x.Card));if(main>=20&&main<=60&&deck.Length-main<=15&&deck.GroupBy(x=>x.Card.Id).All(g=>g.Count()<=3))yield return new PackOption("Deck completo | "+h.Title,5,pr,rule);continue;}
            if(h.Kind=="duelist"&&(prints.Count(x=>RarityV013.Slot(x.Rarity)=="Common")<4||!prints.Any(x=>x.Rarity=="Rare")))continue;
            if(h.Kind=="arsenal"&&(prints.Count(x=>x.Rarity=="Super Rare")<4||!prints.Any(x=>x.Rarity=="Secret Rare")))continue;
            if(h.Kind=="duelist"||h.Kind=="arsenal"){yield return new PackOption("Booster | "+h.Title,4,pr,rule);if(h.Boxes>0)yield return new PackOption("Box | "+h.Title,6,pr,rule);}
            else yield return new PackOption("Colecionável | "+h.Title,7,pr,rule);
        }
    }
    Pull[] DrawHistorical(PackOption option,Dictionary<string,PityCounter> staged){var h=Historical(option);var prints=HistoricalRows(option);int packs=option.Category==6?h.Boxes:1;return OpenWithPity(option,packs,()=>h.Expansion&&h.Kind!="fixed"?ExpansionRules.Draw(h,prints,Random.Shared):MuseumRules.Draw(h,prints,Random.Shared),staged,0);}
    string HistoricalInfo(PackOption p){var h=Historical(p);if(h.Expansion&&h.Kind!="fixed")return h.Date+" • "+ExpansionRules.Description(h)+(p.Category==6?$" • {h.Boxes} pacotes (simulação independente)":"");return h.Date+" • "+(h.Kind switch{"fixed"=>"Cartas promocionais fixas", "deck"=>"Deck fechado", "meal"=>"Lanche promocional • sorteio uniforme (taxas não confirmadas)","duelist"=>"5 cartas: 3 comuns + 1 rara + 1 comum/foil (taxas estimadas)","arsenal"=>"5 cartas: 4 Super Rare + 1 Secret Rare",_=>h.Kind})+(h.Group!=""?"\nRegistra no museu na primeira compra.":"");}
    void OpenMuseum(){ScanLegendary();using var w=new MuseumWindow(this);EDOTheme.Dialog(w);w.ShowDialog(this);RefreshUi();}
    void ClaimMuseum(MuseumGroup group,IWin32Window owner){if(loading)throw new Exception("Aguarde o catálogo.");ScanLegendary();var d=Legendary(group.RewardId)??throw new Exception("Recompensa ainda não configurada.");state=MuseumRules.Claim(state,historical,group,d,Cutoff,localLegendary.ContainsKey(d.Id));Log("MUSEU: "+group.Name+" completo. Recompensa: "+d.Name);Save();RefreshUi();AutoExport();using var reveal=new RevealForm(new[]{localLegendary[d.Id]},"Recompensa do museu",LoadCardImage,new[]{LegendaryRules.LegendaryRarity});EDOTheme.Dialog(reveal);reveal.ShowDialog(owner);}
    sealed class MuseumWindow:Form {
        readonly Campaign c;readonly ComboBox era=new(){DropDownStyle=ComboBoxStyle.DropDownList,Width=200};readonly FlowLayoutPanel grid=new(){Dock=DockStyle.Fill,AutoScroll=true,WrapContents=true};readonly Label progress=new(){AutoSize=true,ForeColor=Color.Gold};readonly Button claim=new(){Text="Resgatar lendária",AutoSize=true};bool busy;int generation;
        public MuseumWindow(Campaign parent){c=parent;Text="EDO / COLECIONÁVEIS v0.1.3";Size=new Size(1060,740);MinimumSize=new Size(780,550);StartPosition=FormStartPosition.CenterParent;BackColor=Color.FromArgb(22,27,39);ForeColor=Color.White;Font=new Font("Segoe UI",10);
            var root=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=3,Padding=new Padding(12)};root.RowStyles.Add(new RowStyle(SizeType.AutoSize));root.RowStyles.Add(new RowStyle(SizeType.Percent,100));root.RowStyles.Add(new RowStyle(SizeType.AutoSize));var top=new FlowLayoutPanel{AutoSize=true,Dock=DockStyle.Fill};top.Controls.Add(new Label{Text="MUSEU HISTÓRICO",AutoSize=true,ForeColor=Color.Gold,Font=new Font("Segoe UI",16,FontStyle.Bold)});top.Controls.Add(era);top.Controls.Add(progress);root.Controls.Add(top,0,0);root.Controls.Add(grid,0,1);
            var bar=new FlowLayoutPanel{AutoSize=true,Dock=DockStyle.Fill};var save=new Button{Text="Salvar jogo",AutoSize=true};var close=new Button{Text="Voltar",AutoSize=true};bar.Controls.AddRange(new Control[]{claim,save,close});root.Controls.Add(bar,0,2);Controls.Add(root);
            foreach(var b in new[]{claim,save,close}){b.BackColor=Color.FromArgb(47,61,82);b.ForeColor=Color.White;b.FlatStyle=FlatStyle.Flat;}
            foreach(var g in c.historical.Groups)era.Items.Add(g.Name);era.SelectedIndexChanged+=(_,_)=>Populate();if(era.Items.Count>0)era.SelectedIndex=0;
            save.Click+=(_,_)=>{try{c.Save();MessageBox.Show(this,"Save gravado.");}catch(Exception ex){MessageBox.Show(this,ex.Message);}};close.Click+=(_,_)=>Close();claim.Click+=(_,_)=>{if(busy)return;busy=true;try{c.ClaimMuseum(c.historical.Groups[era.SelectedIndex],this);}catch(Exception ex){MessageBox.Show(this,ex.Message);}finally{busy=false;Populate();}};FormClosing+=(_,e)=>{if(busy)e.Cancel=true;};}
        void Clear(){generation++;foreach(var tile in grid.Controls.Cast<Control>().ToArray()){foreach(var pic in tile.Controls.OfType<PictureBox>())pic.Image?.Dispose();tile.Dispose();}grid.Controls.Clear();}
        static Bitmap Fallback(HistoricalProduct h){var bmp=new Bitmap(162,112);using var gr=Graphics.FromImage(bmp);gr.Clear(Color.FromArgb(27,34,47));using var pen=new Pen(Color.FromArgb(190,156,75),2);gr.DrawRectangle(pen,4,4,154,104);using var head=new Font("Segoe UI",9,FontStyle.Bold);using var body=new Font("Segoe UI",8);var kind=(h.Kind switch{"deck"=>"DECK","fixed"=>"PROMO","meal"=>"MEAL","duelist"=>"PACK","arsenal"=>"ARSENAL",_=>"ITEM"});gr.DrawString(kind,head,Brushes.Goldenrod,new RectangleF(0,8,162,18),new StringFormat{Alignment=StringAlignment.Center});gr.DrawString(h.Code,body,Brushes.Gainsboro,new RectangleF(10,30,142,16),new StringFormat{Alignment=StringAlignment.Center});gr.DrawString(h.Title,body,Brushes.White,new RectangleF(10,48,142,48),new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center});return bmp;}
        void Populate(){if(IsDisposed||era.SelectedIndex<0)return;Clear();int gen=generation;var g=c.historical.Groups[era.SelectedIndex];var all=c.historical.Products.Where(x=>x.Group==g.Id).OrderBy(x=>x.Date).ToArray();var items=all.Where(x=>c.state.Collectibles.Contains(x.Id)).ToArray();progress.Text=$"{items.Length}/{all.Length} obtidos • {c.state.Coins} moedas";var def=c.Legendary(g.RewardId);claim.Text=c.state.MuseumRewards.Contains(g.Id)?"Resgatada":def==null?"Recompensa a definir":"Resgatar "+def.Name;claim.Enabled=!busy&&def!=null&&def.Source=="museum"&&LegendaryRules.Unlocked(def,c.Cutoff)&&c.localLegendary.ContainsKey(def.Id)&&c.state.Owned.GetValueOrDefault(def.Id)<def.MaxCopies&&c.state.Pending==""&&!c.state.MuseumRewards.Contains(g.Id)&&MuseumRules.Complete(c.state,c.historical,g);
            if(items.Length==0){grid.Controls.Add(new Label{AutoSize=true,MaximumSize=new Size(920,0),Padding=new Padding(12),ForeColor=Color.Gainsboro,Text="Nenhum colecionável desta coleção foi obtido ainda. Compre os itens na LOJA para eles aparecerem aqui."});return;}
            foreach(var h in items){var tile=new Panel{Width=178,Height=220,Margin=new Padding(7),BackColor=Color.FromArgb(36,45,61)};var pic=new PictureBox{Bounds=new Rectangle(8,6,162,112),SizeMode=PictureBoxSizeMode.Zoom,BackColor=Color.FromArgb(27,34,47)};var label=new Label{Bounds=new Rectangle(5,120,168,55),Text=h.Title,TextAlign=ContentAlignment.MiddleCenter};var status=new Label{Bounds=new Rectangle(5,176,168,36),Text=h.Date+"\nObtido",ForeColor=Color.LightGreen,TextAlign=ContentAlignment.MiddleCenter};tile.Controls.AddRange(new Control[]{pic,label,status});grid.Controls.Add(tile);
                var preview=new PackOption(h.Title,7,c.HistoricalProductOf(h),new ShopRule{HistoricalId=h.Id});_ = Art(preview,pic,gen,h);}}
        async Task Art(PackOption p,PictureBox pic,int gen,HistoricalProduct h){var im=await c.LoadProductArt(p);if(IsDisposed||pic.IsDisposed||gen!=generation){im?.Dispose();return;}pic.Image=im??Fallback(h);}        
        protected override void Dispose(bool disposing){if(disposing)Clear();base.Dispose(disposing);}
    }
}
