using System.Text;
using System.Text.Json;

// Classification for campaign acquisition, not an assertion about physical foiling.
public static class RarityV013 {
    public const string Unknown="Sem registro";
    public static string Normalize(string? value) {
        var s=(value??"").Trim().Replace('’','\'');
        return s.ToUpperInvariant() switch {
            "N" or "NORMAL" or "COMMON" or "COMMON / SHORT PRINT"=>"Common", "R" or "RARE"=>"Rare",
            "SR" or "SUPER RARE"=>"Super Rare", "UR" or "ULTRA RARE"=>"Ultra Rare",
            "SCR" or "SECRET RARE"=>"Secret Rare", "SHORT PRINT" or "SUPER SHORT PRINT"=>"Short Print",
            "STARFOIL" or "STARFOIL RARE"=>"Starfoil Rare", "SHATTERFOIL" or "SHATTERFOIL RARE"=>"Shatterfoil Rare",
            "MOSAIC" or "MOSAIC RARE"=>"Mosaic Rare", "COLLECTORS RARE" or "COLLECTOR'S RARE"=>"Collector's Rare",
            "ULTIMATE RARE"=>"Ultimate Rare", "GHOST RARE"=>"Ghost Rare", "GOLD RARE"=>"Gold Rare",
            "GOLD SECRET RARE"=>"Gold Secret Rare", "GHOST/GOLD RARE" or "GHOST GOLD RARE"=>"Ghost/Gold Rare",
            "PRISMATIC SECRET RARE"=>"Prismatic Secret Rare", "PLATINUM SECRET RARE"=>"Platinum Secret Rare",
            "PLATINUM RARE"=>"Platinum Rare", "STARLIGHT RARE"=>"Starlight Rare", "QUARTER CENTURY SECRET RARE"=>"Quarter Century Secret Rare",
            "PRISMATIC COLLECTOR'S RARE"=>"Prismatic Collector's Rare", "PRISMATIC ULTIMATE RARE"=>"Prismatic Ultimate Rare",
            "" or "UNKNOWN" or "N/A" or "SEM REGISTRO"=>Unknown, _=>s
        };
    }
    public static string Slot(string? s)=>Normalize(s) is "Short Print"?"Common":Normalize(s);
    public static int Tier(string? s)=>Normalize(s) switch {
        "Common" or "Short Print"=>0, "Rare" or "Starfoil Rare" or "Mosaic Rare" or "Shatterfoil Rare"=>1,
        "Super Rare"=>2, "Ultra Rare" or "Ultimate Rare" or "Gold Rare" or "Collector's Rare" or "Prismatic Collector's Rare" or "Prismatic Ultimate Rare" or "Platinum Rare"=>3,
        "Secret Rare" or "Ghost Rare" or "Ghost/Gold Rare" or "Gold Secret Rare" or "Prismatic Secret Rare" or "Platinum Secret Rare" or "Starlight Rare" or "Quarter Century Secret Rare"=>4, _=>-1
    };
    public static string MasterDuel(string? s)=>Normalize(s) switch {"Common"=>"Common","Rare"=>"Rare","Super Rare"=>"Super Rare","Ultra Rare"=>"Ultra Rare",_=>Unknown};
    public static bool HasTcgRarity(string? s)=>!string.Equals(Normalize(s),Unknown,StringComparison.Ordinal);
    public static void Resolve(Card c) {
        c.MasterDuelRarity=MasterDuel(c.MasterDuelRarity);
        foreach(var p in c.Prints) {
            if(HasTcgRarity(p.Rarity)&&p.RaritySource!="Master Duel"&&p.RaritySource!="Sem referência") {p.Rarity=Normalize(p.Rarity);p.RaritySource="TCG";continue;}
            var exact=c.Prints.FirstOrDefault(x=>x!=p&&x.SetName.Equals(p.SetName,StringComparison.OrdinalIgnoreCase)&&x.Code.Equals(p.Code,StringComparison.OrdinalIgnoreCase)&&HasTcgRarity(x.Rarity)&&x.RaritySource!="Master Duel"&&x.RaritySource!="Sem referência");
            if(exact!=null){p.Rarity=Normalize(exact.Rarity);p.RaritySource="TCG";}
            else if(c.MasterDuelRarity!=Unknown){p.Rarity=c.MasterDuelRarity;p.RaritySource="Master Duel";}
            else {p.Rarity=Unknown;p.RaritySource="Sem referência";}
        }
    }
    public static Pull From(Card c,CardPrinting p)=>new Pull(c,p.Code,p.Rarity){Source=p.RaritySource};
    public static string InventoryCode(Pull p)=>p.Source=="Master Duel"?p.Code+" (ref. MD)":p.Code;
    public static string Label(Pull p)=>p.Rarity+(p.Source=="Master Duel"?" (ref. MD)":"");
    public static Pull Weighted(Pull[] options,Random rng,Func<int,int>? owned=null) {
        // IDs, not number of reprints, determine weights; short prints get a lower chance.
        var rows=options.GroupBy(p=>p.Card.Id).Select(g=>g.First()).ToArray();
        if(rows.Length==0)throw new Exception("Não há carta elegível para este espaço.");
        int Weight(Pull p)=>(Normalize(p.Rarity)=="Short Print"?1:3)*(owned!=null&&owned(p.Card.Id)<3?2:1);
        int roll=rng.Next(rows.Sum(Weight));foreach(var p in rows){roll-=Weight(p);if(roll<0)return p;}return rows[^1];
    }
    public static Pull[] Generic(Pull[] source,int size,Random rng) {
        var left=source.DistinctBy(p=>p.Card.Id).ToList();if(size<1||left.Count<size)throw new Exception("Pool insuficiente.");
        int[] weights={55,25,12,6,2,5};var result=new List<Pull>();
        for(int i=0;i<size;i++){
            var groups=left.GroupBy(p=>Math.Max(0,Tier(p.Rarity)<0?5:Tier(p.Rarity))).ToArray();int roll=rng.Next(groups.Sum(g=>weights[g.Key]));
            var group=groups[^1];foreach(var g in groups){roll-=weights[g.Key];if(roll<0){group=g;break;}}
            var p=Weighted(group.ToArray(),rng);result.Add(p);left.RemoveAll(x=>x.Card.Id==p.Card.Id);
        }return result.ToArray();
    }
}
public sealed class PityConfig {
    public bool Enabled {get;set;}=true;
    public int Super {get;set;}=4; public int Ultra {get;set;}=10; public int Secret {get;set;}=20;
    public bool PreferMissingCopies {get;set;}=true;
    public int Limit(int tier)=>tier==2?Super:tier==3?Ultra:Secret;
    public static PityConfig Read(string file){var c=JsonSerializer.Deserialize<PityConfig>(File.ReadAllText(file))??throw new Exception("pity.json inválido.");if(c.Super<1||c.Ultra<c.Super||c.Secret<c.Ultra||c.Secret>10000)throw new Exception("Limites de pity inválidos.");return c;}
}
public sealed class PityCounter {
    public int Super {get;set;} public int Ultra {get;set;} public int Secret {get;set;}
    public int Get(int t)=>Math.Max(0,t==2?Super:t==3?Ultra:Secret);
    public void Set(int t,int n){if(t==2)Super=n;else if(t==3)Ultra=n;else Secret=n;}
    public PityCounter Copy()=>new(){Super=Super,Ultra=Ultra,Secret=Secret};
}
public static class PityRules {
    public static Pull[] Apply(Pull[] pack,Pull[] possible,PityCounter counter,PityConfig cfg,Random rng,Func<int,int> owned,int slot=-1) {
        if(!cfg.Enabled||pack.Length==0)return pack;
        var result=pack.ToArray();int best=result.Max(x=>RarityV013.Tier(x.Rarity));
        // One higher-tier hit satisfies all lower thresholds, including natural hits.
        int highest=possible.Length==0?-1:possible.Max(x=>RarityV013.Tier(x.Rarity));
        for(int t=4;t>=2;t--){if(t>highest||best>=t||counter.Get(t)<cfg.Limit(t)-1)continue;
            int replace=slot>=0?slot:Enumerable.Range(0,result.Length).OrderBy(i=>RarityV013.Tier(result[i].Rarity)).First();
            var used=result.Where((_,i)=>i!=replace).Select(x=>x.Card.Id).ToHashSet();
            var candidates=possible.Where(p=>RarityV013.Tier(p.Rarity)>=t&&!used.Contains(p.Card.Id)).ToArray();
            if(candidates.Length==0)continue; // Keep pending; never manufacture a print or duplicate an ID.
            int level=candidates.Min(p=>RarityV013.Tier(p.Rarity));
            result[replace]=RarityV013.Weighted(candidates.Where(p=>RarityV013.Tier(p.Rarity)==level).ToArray(),rng,cfg.PreferMissingCopies?owned:null);
            best=result.Max(x=>RarityV013.Tier(x.Rarity));break;
        }
        for(int t=2;t<=4;t++)counter.Set(t,t>highest||best>=t?0:Math.Min(cfg.Limit(t),Math.Min(counter.Get(t),cfg.Limit(t))+1));
        return result;
    }
}
public partial class Campaign {
    PityConfig pity=new();
    Dictionary<string,PityCounter> CopyPity()=>state.Pity.ToDictionary(x=>x.Key,x=>x.Value.Copy(),StringComparer.Ordinal);
    string PityKey(PackOption p)=>p.Product==null?"campaign/"+p.Category:IsHistorical(p)?"historical/"+Historical(p).Id:"core/"+p.Product.Code.ToUpperInvariant()+"/"+Key(p.Product.Name);
    bool HasPity(PackOption p)=>p.Category is 0 or 1 or 2 or 3 or 4 or 6;
    // Preserve protected slots of special products: pity only modifies the variable slot.
    bool PityAllowed(PackOption p)=>HasPity(p)&&(!IsHistorical(p)||Historical(p).Kind is "duelist" or "ld5" or "rare7" or "foil9");
    Pull[] PityPool(PackOption p)=>PityAllowed(p)?Obtainable(p):Array.Empty<Pull>();
    string PityInfo(PackOption p,Pull[]? rows=null){if(!pity.Enabled||!PityAllowed(p))return "";var candidates=rows??PityPool(p);int max=candidates.Length==0?-1:candidates.Max(x=>RarityV013.Tier(x.Rarity));if(max<2)return "";
        var progress=state.Pity.GetValueOrDefault(PityKey(p))??new();return "Pity (pacotes): "+string.Join("  •  ",Enumerable.Range(2,3).Where(t=>t<=max).Select(t=>$"{(t==2?"SR+":t==3?"UR+":"SCR+")} {Math.Min(progress.Get(t),pity.Limit(t))}/{pity.Limit(t)}"));}
    Pull[] GenericPrints(int category){return GenericPool(category).DistinctBy(c=>c.Id).Select(c=>{
        var valid=c.Prints.Where(p=>p.RaritySource!="Master Duel"&&RarityV013.Tier(p.Rarity)>=0&&p.RaritySource!="Sem referência"&&PrintInEra(p));
        var best=valid.OrderBy(p=>RarityV013.Tier(p.Rarity)).ThenBy(p=>p.Code,StringComparer.Ordinal).FirstOrDefault();
        if(best!=null)return new Pull(c,"CAMPANHA",best.Rarity){Source="TCG"};
        return new Pull(c,"CAMPANHA",RarityV013.MasterDuel(c.MasterDuelRarity)){Source=RarityV013.MasterDuel(c.MasterDuelRarity)==RarityV013.Unknown?"Sem referência":"Master Duel"};
    }).ToArray();}
    readonly Dictionary<string,DateTime> earliestSetDates=new(StringComparer.Ordinal);
    void IndexRarityDates(){earliestSetDates.Clear();foreach(var p in products){if(!ValidDate(p.Date,out var d))continue;string key=Key(p.Name)+"|"+p.Code.ToUpperInvariant();if(!earliestSetDates.TryGetValue(key,out var old)||d<old)earliestSetDates[key]=d;}}
    bool PrintInEra(CardPrinting p){string prefix=p.Code.Split('-')[0].ToUpperInvariant();return earliestSetDates.TryGetValue(Key(p.SetName)+"|"+prefix,out var d)&&d<=Cutoff&&d<=DateTime.Today;}
    Pull[] OpenWithPity(PackOption p,int count,Func<Pull[]> draw,Dictionary<string,PityCounter> staged,int slot){
        var candidates=PityPool(p);var key=PityKey(p);var result=new List<Pull>();var acquired=new Dictionary<int,int>();
        if(!PityAllowed(p)||!pity.Enabled||candidates.Length==0||candidates.Max(x=>RarityV013.Tier(x.Rarity))<2){for(int i=0;i<count;i++)result.AddRange(draw());return result.ToArray();}
        if(!staged.TryGetValue(key,out var counter))staged[key]=counter=new();
        for(int i=0;i<count;i++){
            Pull[]? pack=null;var highest=candidates.Max(x=>RarityV013.Tier(x.Rarity));
            int due=Enumerable.Range(2,3).Where(t=>t<=highest&&counter.Get(t)>=pity.Limit(t)-1).DefaultIfEmpty(-1).Max();
            for(int attempt=0;attempt<32;attempt++){var trial=counter.Copy();var opened=PityRules.Apply(draw(),candidates,trial,pity,Random.Shared,id=>state.Owned.GetValueOrDefault(id)+acquired.GetValueOrDefault(id),slot);
                if(due>=2&&opened.Max(x=>RarityV013.Tier(x.Rarity))<due)continue;
                pack=opened;counter=trial;staged[key]=counter;break;}
            if(pack==null)throw new Exception("Garantia incompatível com o pool; nada foi cobrado.");foreach(var x in pack)acquired[x.Card.Id]=acquired.GetValueOrDefault(x.Card.Id)+1;result.AddRange(pack);}return result.ToArray();
    }
    // All cards/prints in the downloaded snapshot, not just the current era. This is an audit of the provider, not independent verification of all Konami printings.
    void AuditRarities(){if(allCards.Count==0)return;try{
        string clean(string s)=>s.Replace('\t',' ').Replace('\r',' ').Replace('\n',' ');
        var output=new List<string>{"ID\tCarta\tPrimeiro TCG\tConjunto\tImpressão\tRaridade\tFonte\tMaster Duel"};
        foreach(var c in allCards.OrderBy(x=>x.Id)){if(c.Prints.Count==0)output.Add($"{c.Id}\t{clean(c.Name)}\t{c.FirstTcg}\t\t\t{RarityV013.Unknown}\tSem impressão TCG (não cria produto)\t{c.MasterDuelRarity}");
            foreach(var p in c.Prints)output.Add($"{c.Id}\t{clean(c.Name)}\t{c.FirstTcg}\t{clean(p.SetName)}\t{clean(p.Code)}\t{clean(p.Rarity)}\t{clean(p.RaritySource)}\t{c.MasterDuelRarity}");}
        File.WriteAllLines(Path.Combine(Home,"auditoria-raridades-v013.tsv"),output,new UTF8Encoding(true));
        var groups=allCards.SelectMany(c=>c.Prints.Select(p=>(Card:c,Print:p))).GroupBy(x=>Key(x.Print.SetName)).ToDictionary(g=>g.Key,g=>g.ToArray());
        var lines=new List<string>{"Data\tCódigo\tProduto\tCartas distintas\tImpressões TCG\tInferidas MD\tSem referência\tEstado da receita"};
        foreach(var pr in products.OrderBy(p=>p.Date).ThenBy(p=>p.Name)){
            var raw=groups.GetValueOrDefault(Key(pr.Name))??Array.Empty<(Card Card,CardPrinting Print)>();
            var rows=raw.Where(x=>x.Print.Code.StartsWith(pr.Code+"-",StringComparison.OrdinalIgnoreCase)).Select(x=>RarityV013.From(x.Card,x.Print)).DistinctBy(x=>(x.Card.Id,x.Code,x.Rarity)).ToArray();
            var h=historical.Products.FirstOrDefault(x=>x.Code.Equals(pr.Code,StringComparison.OrdinalIgnoreCase)&&Key(x.Name)==Key(pr.Name));var rule=RuleFor(pr);string st="Sem receita";
            try{if(h!=null){if(h.Expansion&&h.Kind!="fixed"){ExpansionRules.Draw(h,ExpansionRows(h, false),new Random(7),false);st="Receita validada na amostra";}else{MuseumRules.Draw(h,rows,new Random(7));st="Receita validada na amostra";}}
                else if(rule?.Kind=="booster"&&!IsBoosterVariant(pr.Name)){var profile=Profile(pr);if(!RarityDraw.CanPack(rows,profile))throw new Exception("Slots/pool incompletos");st="Core: receita compatível";}
                else if(rule?.Kind=="deck"){var deck=FixedDeck(pr,rule,allCards);st=deck.Length>0?"Deck: quantidade compatível":"Deck incompleto";}}
            catch(Exception ex){st="PENDENTE: "+clean(ex.Message);}
            lines.Add($"{pr.Date}\t{pr.Code}\t{clean(pr.Name)}\t{rows.Select(x=>x.Card.Id).Distinct().Count()}\t{rows.Count(x=>x.Source=="TCG")}\t{rows.Count(x=>x.Source=="Master Duel")}\t{rows.Count(x=>x.Rarity==RarityV013.Unknown)}\t{st}");}
        File.WriteAllLines(Path.Combine(Home,"auditoria-produtos-v013.tsv"),lines,new UTF8Encoding(true));
    }catch(Exception ex){try{File.WriteAllText(Path.Combine(Home,"auditoria-v013-erro.txt"),ex.Message);}catch{}}}
}
