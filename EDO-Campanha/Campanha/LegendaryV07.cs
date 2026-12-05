using System.Drawing;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows.Forms;

public sealed class LegendaryDefinition {
    public int Id {get;set;}
    public string Name {get;set;}="";
    public int UnlockYear {get;set;}=2003;
    public int CraftCost {get;set;}=300;
    public string Source {get;set;}="craft";
    public int MaxCopies {get;set;}=1;
}
public record MaterialUse(int Id,string? Printing,int Count);

// Pure rules: no file writes and no changes to the source save until a complete plan exists.
public static class LegendaryRules {
    public const string LegendaryRarity="Legendary (Anime)";
    public static List<LegendaryDefinition> Read(string path){
        var list=JsonSerializer.Deserialize<List<LegendaryDefinition>>(File.ReadAllText(path),new JsonSerializerOptions{PropertyNameCaseInsensitive=true})??throw new Exception("legendary_cards.json inválido.");
        if(list.Any(x=>x==null||x.Id<=0||string.IsNullOrWhiteSpace(x.Name)||x.UnlockYear<2003||x.UnlockYear>9999||x.CraftCost<=0||(x.Source!="craft"&&x.Source!="museum")||x.MaxCopies<1||x.MaxCopies>3)||list.Select(x=>x.Id).Distinct().Count()!=list.Count)throw new Exception("IDs, custos, anos ou limites inválidos em legendary_cards.json.");
        return list;
    }
    public static bool Unlocked(LegendaryDefinition d,DateTime cutoff)=>cutoff.Year>=d.UnlockYear;
    public static int DeckLimit(LegendaryDefinition? d,int owned,bool checkOwned)=>Math.Min(d?.MaxCopies??3,checkOwned?Math.Max(0,owned):3);
    // Unknown old copies are usable, but only after identified Common copies and before known rares.
    // Unknown nonstandard rarities rank last, protecting them rather than guessing their value.
    static int Rank(string? key)=>key==null?1:key.Split(" | ").Last() switch {
        "Common"=>0,"Rare"=>2,"Super Rare"=>3,"Ultra Rare"=>4,"Secret Rare"=>5,
        "Ultimate Rare"=>6,"Ghost Rare"=>7,"Starlight Rare" or "Quarter Century Secret Rare"=>8,_=>9};
    static bool IsMaterial(int id,ISet<int> normal,ISet<int> special)=>normal.Contains(id)&&!special.Contains(id);
    public static long Excess(SaveData s,ISet<int> normal,ISet<int> special)=>s.Owned.Where(p=>IsMaterial(p.Key,normal,special)).Sum(p=>Math.Max(0L,(long)p.Value-3));
    public static List<MaterialUse> Plan(SaveData s,ISet<int> normal,ISet<int> special,int cost){
        if(cost<=0||Excess(s,normal,special)<cost)throw new Exception("Cartas excedentes insuficientes.");
        var candidates=new List<MaterialUse>();var budgets=new Dictionary<int,int>();
        foreach(var p in s.Owned.Where(p=>p.Value>3&&IsMaterial(p.Key,normal,special))){
            budgets[p.Key]=p.Value-3;
            var known=s.OwnedPrints.GetValueOrDefault(p.Key)??new Dictionary<string,int>();
            long tracked=known.Values.Sum(x=>(long)x);
            if(known.Values.Any(v=>v<0)||tracked>p.Value)throw new Exception($"Raridades inconsistentes na coleção (ID {p.Key}). Nenhum material consumido.");
            if(tracked<p.Value)candidates.Add(new(p.Key,null,(int)(p.Value-tracked)));
            candidates.AddRange(known.Where(x=>x.Value>0).Select(x=>new MaterialUse(p.Key,x.Key,x.Value)));
        }
        var plan=new List<MaterialUse>();int remaining=cost;
        foreach(var p in candidates.OrderBy(x=>Rank(x.Printing)).ThenBy(x=>x.Id).ThenBy(x=>x.Printing,StringComparer.Ordinal)){
            int use=Math.Min(remaining,Math.Min(budgets[p.Id],p.Count));if(use==0)continue;
            plan.Add(p with {Count=use});budgets[p.Id]-=use;remaining-=use;if(remaining==0)break;
        }
        if(remaining!=0)throw new Exception("Não foi possível reservar os materiais.");return plan;
    }
    // Create a new save, leaving the old one untouched even if validation or serialization fails.
    public static SaveData Craft(SaveData old,LegendaryDefinition d,ISet<int> normal,ISet<int> special,DateTime cutoff,bool installed){
        if(d.Source!="craft"||!special.Contains(d.Id)||!Unlocked(d,cutoff)||!installed)throw new Exception("Carta lendária indisponível nesta época ou no banco local do EDOPro.");
        if(old.Pending!=""||!old.Starter)throw new Exception("Finalize o duelo e receba seu deck inicial antes de forjar.");
        if(old.Owned.GetValueOrDefault(d.Id)>=d.MaxCopies)throw new Exception("Limite de cópias lendárias atingido.");
        var plan=Plan(old,normal,special,d.CraftCost);
        var s=JsonSerializer.Deserialize<SaveData>(JsonSerializer.Serialize(old))??throw new Exception("Não foi possível copiar o save.");
        foreach(var p in plan){s.Owned[p.Id]-=p.Count;if(p.Printing!=null){var prints=s.OwnedPrints[p.Id];prints[p.Printing]-=p.Count;if(prints[p.Printing]==0)prints.Remove(p.Printing);if(prints.Count==0)s.OwnedPrints.Remove(p.Id);}}
        s.Owned[d.Id]=s.Owned.GetValueOrDefault(d.Id)+1;
        if(!s.OwnedPrints.TryGetValue(d.Id,out var variants))s.OwnedPrints[d.Id]=variants=new();
        string key="FORJA | "+LegendaryRarity;variants[key]=variants.GetValueOrDefault(key)+1;
        return s;
    }
}

// Windows 10/11 built-in SQLite. Only SELECT against local .cdb files, opened read-only.
public static class LegendaryLocalDb {
    const string Dll="winsqlite3.dll";
    [DllImport(Dll,CallingConvention=CallingConvention.Cdecl)] static extern int sqlite3_open_v2([MarshalAs(UnmanagedType.LPUTF8Str)] string name,out IntPtr db,int flags,IntPtr vfs);
    [DllImport(Dll,CallingConvention=CallingConvention.Cdecl)] static extern int sqlite3_close(IntPtr db);
    [DllImport(Dll,CallingConvention=CallingConvention.Cdecl)] static extern int sqlite3_prepare_v2(IntPtr db,[MarshalAs(UnmanagedType.LPUTF8Str)] string sql,int bytes,out IntPtr stmt,IntPtr tail);
    [DllImport(Dll,CallingConvention=CallingConvention.Cdecl)] static extern int sqlite3_step(IntPtr stmt);
    [DllImport(Dll,CallingConvention=CallingConvention.Cdecl)] static extern int sqlite3_column_int(IntPtr stmt,int col);
    [DllImport(Dll,CallingConvention=CallingConvention.Cdecl)] static extern IntPtr sqlite3_column_text(IntPtr stmt,int col);
    [DllImport(Dll,CallingConvention=CallingConvention.Cdecl)] static extern int sqlite3_finalize(IntPtr stmt);
    static string Text(IntPtr s,int i)=>Marshal.PtrToStringUTF8(sqlite3_column_text(s,i))??"";
    public static Dictionary<int,Card> Scan(string root,IEnumerable<LegendaryDefinition> definitions){
        var wanted=definitions.ToDictionary(x=>x.Id);var result=new Dictionary<int,Card>();
        if(wanted.Count==0||!Directory.Exists(root))return result;
        var paths=new List<string>(Directory.GetFiles(root,"*.cdb",SearchOption.TopDirectoryOnly));
        var options=new EnumerationOptions{RecurseSubdirectories=true,IgnoreInaccessible=true,AttributesToSkip=FileAttributes.ReparsePoint|FileAttributes.System|FileAttributes.Hidden};
        foreach(string name in new[]{"expansions","repositories","repo","database","databases"}){string dir=Path.Combine(root,name);if(Directory.Exists(dir))paths.AddRange(Directory.EnumerateFiles(dir,"*.cdb",options));}
        foreach(string path in paths.Distinct(StringComparer.OrdinalIgnoreCase)){
            if(result.Count==wanted.Count)break;
            IntPtr db=IntPtr.Zero,stmt=IntPtr.Zero;
            try{
                if(sqlite3_open_v2(path,out db,1,IntPtr.Zero)!=0)continue;
                string ids=string.Join(",",wanted.Keys.Where(id=>!result.ContainsKey(id)).Select(id=>id.ToString(CultureInfo.InvariantCulture)));
                if(sqlite3_prepare_v2(db,"SELECT d.id,d.type,t.name FROM datas d JOIN texts t ON t.id=d.id WHERE d.id IN ("+ids+")",-1,out stmt,IntPtr.Zero)!=0)continue;
                while(sqlite3_step(stmt)==100){int id=sqlite3_column_int(stmt,0),type=sqlite3_column_int(stmt,1);if(!wanted.TryGetValue(id,out var def)||type==0||string.IsNullOrWhiteSpace(Text(stmt,2)))continue;
                    string kind=(type&0x4000000)!=0?"Link Monster":(type&0x800000)!=0?"XYZ Monster":(type&0x2000)!=0?"Synchro Monster":(type&0x40)!=0?"Fusion Monster":(type&1)!=0?"Effect Monster":(type&2)!=0?"Spell Card":(type&4)!=0?"Trap Card":"Other";
                    result[id]=new Card{Id=id,Name=def.Name,Type=kind};
                }
            }finally{if(stmt!=IntPtr.Zero)sqlite3_finalize(stmt);if(db!=IntPtr.Zero)sqlite3_close(db);}
        }
        return result;
    }
}

public partial class Campaign {
    readonly Button forgeButton=new(){Text="LEGENDARY CRAFTING",AutoSize=true};
    List<LegendaryDefinition> legendary=new();
    Dictionary<int,Card> localLegendary=new();
    string legendaryScanMessage="";
    HashSet<int> SpecialIds()=>legendary.Select(x=>x.Id).ToHashSet();
    HashSet<int> NormalIds()=>allCards.Select(x=>x.Id).Where(x=>!legendary.Any(d=>d.Id==x)).ToHashSet();
    void ReadLegendary(){legendary=LegendaryRules.Read(Path.Combine(ShopRoot,"legendary_cards.json"));}
    void ScanLegendary(){try{localLegendary=LegendaryLocalDb.Scan(state.Edo,legendary);legendaryScanMessage="";}catch(Exception ex){localLegendary=new();legendaryScanMessage="Banco local: "+ex.Message;}}
    LegendaryDefinition? Legendary(int id)=>legendary.FirstOrDefault(x=>x.Id==id);
    IEnumerable<LegendaryDefinition> AvailableLegendary(DateTime date)=>legendary.Where(d=>LegendaryRules.Unlocked(d,date)&&localLegendary.ContainsKey(d.Id));
    Card? EligibleCard(int id){var d=Legendary(id);if(d!=null)return LegendaryRules.Unlocked(d,Cutoff)?localLegendary.GetValueOrDefault(id):null;
        var card=byId.GetValueOrDefault(id);return card!=null&&Legendary(card.Id)==null?card:null;}
    int AllowedCopies(int canonical,bool owned)=>LegendaryRules.DeckLimit(Legendary(canonical),state.Owned.GetValueOrDefault(canonical),owned);
    string? LegendaryProblem(int id){var d=Legendary(id);if(d==null)return null;return d.Name+(!LegendaryRules.Unlocked(d,Cutoff)?$" (libera em {d.UnlockYear})":!localLegendary.ContainsKey(id)?" (não encontrada no .cdb local)":" (Legendary)");}
    IEnumerable<(int id,int limit)> LegendaryRows(DateTime date,bool owned,bool filter=false)=>AvailableLegendary(date).Where(d=>!owned||state.Owned.GetValueOrDefault(d.Id)>0).Select(d=>(d.Id,owned&&!filter?AllowedCopies(d.Id,true):d.MaxCopies));
    void OpenForge(){if(loading)return;ScanLegendary();using var win=new ForgeWindow(this);EDOTheme.Dialog(win);win.ShowDialog(this);RefreshUi();}
    void Forge(LegendaryDefinition def,IWin32Window owner){
        if(editorSession||quickActiveV015)throw new Exception("Feche o editor ou Quick Duel antes de forjar.");
        if(def.Source!="craft"||loading||state.Pending!=""||!state.Starter)throw new Exception("Carta exclusiva de coleção ou campanha indisponível.");
        ScanLegendary();var normals=NormalIds();var specials=SpecialIds();if(!localLegendary.ContainsKey(def.Id))throw new Exception("ID não encontrado no banco local do EDOPro. "+legendaryScanMessage);
        if(!LegendaryRules.Unlocked(def,Cutoff)||state.Owned.GetValueOrDefault(def.Id)>=def.MaxCopies)throw new Exception("Carta bloqueada ou limite atingido.");
        var plan=LegendaryRules.Plan(state,normals,specials,def.CraftCost);
        string detail=string.Join("\n",plan.GroupBy(x=>x.Id).Select(g=>$"{g.Sum(x=>x.Count)}x {allById.GetValueOrDefault(g.Key)?.Name??g.Key.ToString()}"));
        if(MessageBox.Show(owner,$"Forjar {def.Name} por {def.CraftCost} excedentes? Nenhuma moeda será gasta.\n\n{detail}\n\nAs três primeiras cópias serão preservadas.","Confirmar fabricação",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
        // The monitor timer may run during a modal dialog; revalidate current state and inputs.
        if(loading||editorSession||quickActiveV015||state.Pending!="")throw new Exception("O estado da campanha mudou; tente novamente.");
        ScanLegendary();var current=LegendaryRules.Plan(state,normals,specials,def.CraftCost);
        if(!current.SequenceEqual(plan))throw new Exception("Os materiais mudaram; confirme novamente.");
        state=LegendaryRules.Craft(state,def,normals,specials,Cutoff,localLegendary.ContainsKey(def.Id));
        Log($"LEGENDARY: {def.Name} forjada (-{def.CraftCost} excedentes, 0 moedas).");Save();RefreshUi();
        try{Export();status.Text="Carta lendária salva. Reinicie o EDOPro para atualizar as listas.";}catch(Exception ex){status.Text="Carta salva; exportação das listas falhou: "+ex.Message;MessageBox.Show(owner,status.Text,"Forja");}
        using var reveal=new RevealForm(new[]{localLegendary.GetValueOrDefault(def.Id)??new Card{Id=def.Id,Name=def.Name}},"Legendary Crafting",LoadCardImage,new[]{LegendaryRules.LegendaryRarity});EDOTheme.Dialog(reveal);reveal.ShowDialog(owner);
    }
    sealed class ForgeWindow:Form {
        readonly Campaign c;readonly Label count=new(){AutoSize=true,ForeColor=Color.Gold,Font=new Font("Segoe UI",17,FontStyle.Bold)};
        readonly Label help=new(){AutoSize=true,MaximumSize=new Size(870,0)};
        readonly FlowLayoutPanel tiles=new(){Dock=DockStyle.Fill,AutoScroll=true,WrapContents=true};
        readonly List<(LegendaryDefinition def,Label label,Button button)> entries=new();readonly System.Windows.Forms.Timer pulse=new(){Interval=500};bool busy;
        public ForgeWindow(Campaign parent){c=parent;Text="EDO / CRAFTING LENDÁRIO v0.1.0";Size=new Size(930,680);MinimumSize=new Size(600,500);StartPosition=FormStartPosition.CenterParent;BackColor=Color.FromArgb(22,27,39);ForeColor=Color.White;Font=new Font("Segoe UI",10);
            var root=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=4,Padding=new Padding(16)};root.RowStyles.Add(new RowStyle(SizeType.AutoSize));root.RowStyles.Add(new RowStyle(SizeType.AutoSize));root.RowStyles.Add(new RowStyle(SizeType.Percent,100));root.RowStyles.Add(new RowStyle(SizeType.AutoSize));root.Controls.Add(count,0,0);root.Controls.Add(help,0,1);root.Controls.Add(tiles,0,2);
            var bar=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoSize=true};var scan=new Button{Text="Verificar cartas locais",AutoSize=true};var save=new Button{Text="Salvar jogo",AutoSize=true};var close=new Button{Text="Voltar",AutoSize=true};bar.Controls.AddRange(new Control[]{scan,save,close});root.Controls.Add(bar,0,3);Controls.Add(root);
            scan.Click+=(_,_)=>{if(busy)return;c.ScanLegendary();UpdateView();};save.Click+=(_,_)=>{try{c.Save();MessageBox.Show(this,"Save gravado.");}catch(Exception ex){MessageBox.Show(this,ex.Message);}};close.Click+=(_,_)=>Close();
            foreach(var d in c.legendary.Where(x=>x.Source=="craft")){var tile=new Panel{Width=250,Height=385,Margin=new Padding(8),BackColor=Color.FromArgb(36,45,61)};var pic=new PictureBox{Bounds=new Rectangle(55,8,140,205),SizeMode=PictureBoxSizeMode.Zoom};var name=new Label{Bounds=new Rectangle(8,220,234,50),Text=d.Name,TextAlign=ContentAlignment.MiddleCenter,Font=new Font("Segoe UI",11,FontStyle.Bold)};var label=new Label{Bounds=new Rectangle(8,272,234,65),TextAlign=ContentAlignment.MiddleCenter};var btn=new Button{Bounds=new Rectangle(12,337,226,38),Text="Forjar",BackColor=Color.FromArgb(85,66,35),ForeColor=Color.Gold,FlatStyle=FlatStyle.Flat};tile.Controls.AddRange(new Control[]{pic,name,label,btn});tiles.Controls.Add(tile);entries.Add((d,label,btn));btn.Click+=(_,_)=>{if(busy)return;busy=true;UpdateView();try{c.Forge(d,this);}catch(Exception ex){MessageBox.Show(this,ex.Message,"Forja");}finally{busy=false;UpdateView();}};_ = FillImage(d,pic);}
            pulse.Tick+=(_,_)=>UpdateView();pulse.Start();FormClosing+=(_,e)=>{if(busy)e.Cancel=true;};UpdateView();}
        async Task FillImage(LegendaryDefinition d,PictureBox p){var image=await c.LoadCardImage(new Card{Id=d.Id,Name=d.Name});if(IsDisposed||p.IsDisposed){image?.Dispose();return;}p.Image=image;}
        void UpdateView(){if(IsDisposed)return;long total=LegendaryRules.Excess(c.state,c.NormalIds(),c.SpecialIds());count.Text=$"FORJA LENDÁRIA • {total:N0} excedentes";help.Text="Somente cópias acima de 3, de cartas conhecidas do TCG. Comuns primeiro; raridades altas protegidas quando possível. Sem custo em moedas. "+(c.legendaryScanMessage!=""?c.legendaryScanMessage:"");foreach(var entry in entries){var d=entry.def;bool available=c.localLegendary.ContainsKey(d.Id),unlocked=LegendaryRules.Unlocked(d,c.Cutoff);int have=c.state.Owned.GetValueOrDefault(d.Id);entry.label.Text=$"{d.CraftCost} excedentes • Era {d.UnlockYear}\n{have}/{d.MaxCopies} obtidas\n"+(!unlocked?"Bloqueada":!available?"ID não encontrado no EDOPro":"Disponível");entry.button.Text=have>=d.MaxCopies?"Obtida":"Forjar carta";entry.button.Enabled=!busy&&!c.loading&&c.state.Pending==""&&c.state.Starter&&available&&unlocked&&have<d.MaxCopies&&total>=d.CraftCost;}}
        protected override void Dispose(bool disposing){if(disposing){pulse.Stop();pulse.Dispose();foreach(var tile in tiles.Controls.OfType<Panel>())foreach(var p in tile.Controls.OfType<PictureBox>())p.Image?.Dispose();}base.Dispose(disposing);}
    }
}
