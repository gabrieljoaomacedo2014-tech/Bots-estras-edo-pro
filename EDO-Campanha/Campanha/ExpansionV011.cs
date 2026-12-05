using System.Text.Json;
using System.Text.RegularExpressions;

public sealed class ExpansionEntry {
    public string Code {get;set;}=""; public string Name {get;set;}=""; public int Year {get;set;} public string Kind {get;set;}="";
    public int Count {get;set;} public int Boxes {get;set;} public int Price {get;set;}
    public Dictionary<string,int> ExtraCopies {get;set;}=new(); public string Bonus {get;set;}="";
}
public sealed class ExpansionConfig {
    public List<ExpansionEntry> Products {get;set;}=new(); public List<MuseumGroup> MuseumGroups {get;set;}=new();
    public static ExpansionConfig Read(string path){var c=JsonSerializer.Deserialize<ExpansionConfig>(File.ReadAllText(path))??throw new Exception("Catálogo complementar inválido.");
        if(c.Products.Any(e=>e.Code.Length==0||!e.Code.All(char.IsAsciiLetterOrDigit)||e.Name.Length==0||e.Year<2002||e.Year>2026||e.Count<1||e.Count>75||e.Price<1||e.Boxes<0||e.Boxes>60||!new[]{"deck","bonusdeck","arsenal","duelist","ld5","legend5","rare7","tin18","tin13","tin24","gold25","ra01","ra02","mega11","battle1","battle2","battle3","star3","shatter3","world5","foil9","ultra5","charmdeck","bonanza","mayhem","starterplus","goldghost25","gold5","secret5","mega9"}.Contains(e.Kind)||e.ExtraCopies.Values.Any(n=>n<1||n>2))||c.Products.GroupBy(e=>(e.Code,e.Name)).Any(g=>g.Count()!=1)||c.MuseumGroups.Any(g=>g.RewardId!=0)||c.MuseumGroups.Select(g=>g.Id).Distinct().Count()!=c.MuseumGroups.Count)throw new Exception("Regras complementares inválidas.");return c;}
}
public static class ExpansionRules {
    // Only real printing rarities; aliases are for matching, not for rewriting the inventory.
    internal static string R(string s)=>RarityV013.Normalize(s);
    static bool Is(Pull p,string r)=>RarityV013.Slot(p.Rarity).Equals(r,StringComparison.OrdinalIgnoreCase);
    internal static bool BonusRarity(Pull p,string bonus)=>Is(p,"Secret Rare")||Is(p,bonus);
    public static string[] Slots(string kind)=>kind switch {
        "arsenal"=>new[]{"Secret Rare","Super Rare","Super Rare","Super Rare","Super Rare"},
        "mega9"=>new[]{"Secret Rare","Ultra Rare","Super Rare","Rare"}.Concat(Enumerable.Repeat("Common",5)).ToArray(),
        "mega11"=>new[]{"Secret Rare","Ultra Rare","Super Rare","Rare"}.Concat(Enumerable.Repeat("Common",7)).ToArray(),
        "battle1"=>new[]{"Starfoil Rare","Rare","Common","Common","Common"},
        "battle2"=>new[]{"Mosaic Rare","Rare","Common","Common","Common"},
        "battle3"=>new[]{"Shatterfoil Rare","Rare","Common","Common","Common"},
        "star3"=>new[]{"Starfoil Rare","Common","Common"},"shatter3"=>new[]{"Shatterfoil Rare","Common","Common"},
        "world5"=>new[]{"Prismatic Secret Rare","Super Rare","Super Rare","Super Rare","Super Rare"},
        "foil9"=>new[]{"Super Rare","Rare"}.Concat(Enumerable.Repeat("Common",7)).ToArray(),
        "ultra5"=>Enumerable.Repeat("Ultra Rare",5).ToArray(),
        "bonanza"=>new[]{"Platinum Secret Rare","Secret Rare","Ultra Rare","Ultra Rare","Super Rare"},
        "legend5" or "mayhem"=>new[]{"Secret Rare","Ultra Rare","Ultra Rare","Ultra Rare","Ultra Rare"},
        "rare7"=>new[]{"Super Rare","Rare","Rare","Rare","Rare","Rare","Rare"},
        "ld5"=>new[]{"Common","Rare","Common","Common","Common"},
        "duelist"=>new[]{"Common","Rare","Common","Common","Common"},
        "tin18"=>new[]{"Prismatic Secret Rare","Ultra Rare","Ultra Rare","Super Rare","Super Rare","Rare"}.Concat(Enumerable.Repeat("Common",12)).ToArray(),
        "goldghost25"=>new[]{"Ghost/Gold Rare","Gold Rare","Gold Rare"}.Concat(Enumerable.Repeat("Common",22)).ToArray(),
        "gold5"=>new[]{"Gold Secret Rare","Gold Secret Rare","Gold Rare","Gold Rare","Gold Rare"},
        "secret5"=>Enumerable.Repeat("Secret Rare",5).ToArray(),
        "gold25"=>Enumerable.Repeat("Gold Rare",3).Concat(Enumerable.Repeat("Common",22)).ToArray(),
        "ra01"=>new[]{"Secret Rare","Ultra Rare","Ultra Rare","Super Rare","Super Rare"},
        "ra02"=>new[]{"Secret Rare","Secret Rare","Ultra Rare","Ultra Rare","Ultra Rare","Ultra Rare","Super Rare","Super Rare","Super Rare"},
        "tin24"=>new[]{"Quarter Century Secret Rare","Prismatic Secret Rare","Ultra Rare","Ultra Rare","Ultra Rare"}.Concat(Enumerable.Repeat("Common",8)).ToArray(),
        "tin13"=>new[]{"Starlight Rare","Prismatic Secret Rare","Ultra Rare","Ultra Rare","Ultra Rare"}.Concat(Enumerable.Repeat("Common",8)).ToArray(),
        _=>throw new Exception("Receita não classificada.")};
    static (string,double)[] VariableOdds(string kind)=>kind switch{
        "rare7"=>new[]{("Starlight Rare",.0035),("Collector's Rare",.0125),("Ultra Rare",.125)},
        "ld5" or "duelist"=>new[]{("Ghost Rare",.0035),("Ultimate Rare",.025),("Ultra Rare",.0833),("Super Rare",.20)},
        "legend5"=>new[]{("Quarter Century Secret Rare",.0139),("Starlight Rare",.0035)},
        "mayhem"=>new[]{("Starlight Rare",.0035)},
        "foil9"=>new[]{("Secret Rare",.0833),("Ultra Rare",.1667)},_=>Array.Empty<(string,double)>()};
    static string Variable(string kind,Pull[] source,Random rng){var odds=VariableOdds(kind);
        var roll=rng.NextDouble();foreach(var (r,chance) in odds){if(!source.Any(p=>Is(p,r)))continue;roll-=chance;if(roll<0)return r;}return Slots(kind)[0];}
    static string[] Upgrades(string rarity)=>rarity=="Secret Rare"?new[]{"Platinum Secret Rare","Quarter Century Secret Rare"}:rarity=="Ultra Rare"?new[]{"Collector's Rare","Ultimate Rare","Prismatic Collector's Rare","Prismatic Ultimate Rare"}:Array.Empty<string>();
    internal static bool FixedKind(string kind)=>kind is "deck" or "bonusdeck" or "charmdeck" or "starterplus";
    internal static Pull[] Possible(HistoricalProduct h,Pull[] source){
        if(FixedKind(h.Kind)){var fixedRows=Deck(h,source,false,new Random(0));if(h.Kind=="starterplus")return fixedRows.Concat(source.Where(IsStarterBonus)).DistinctBy(x=>(x.Card.Id,x.Code,x.Rarity)).ToArray();var ids=fixedRows.Select(x=>x.Card.Id).ToHashSet();return h.Kind=="charmdeck"?source.Where(x=>ids.Contains(x.Card.Id)&&(fixedRows.Any(y=>y.Code==x.Code&&y.Rarity==x.Rarity)||CharmVariant(x))).ToArray():h.Bonus!=""?fixedRows.Concat(source.Where(x=>ids.Contains(x.Card.Id)&&(Is(x,"Secret Rare")||Is(x,h.Bonus)&&source.Any(y=>y.Card.Id==x.Card.Id&&Is(y,"Secret Rare"))))).DistinctBy(x=>(x.Card.Id,x.Code,x.Rarity)).ToArray():fixedRows;}
        var slots=Slots(h.Kind);var allowed=slots.Concat(VariableOdds(h.Kind).Where(x=>x.Item2>0).Select(x=>x.Item1)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        if(h.Kind is "ra01" or "ra02" or "bonanza")foreach(var r in slots.Skip(h.Kind=="bonanza"?1:0).SelectMany(Upgrades))allowed.Add(r);
        if(h.Kind=="bonanza"){allowed.Add("Quarter Century Secret Rare");return source.Where(x=>Number(x)>0&&(Nostalgia(x)?Is(x,"Platinum Secret Rare")||Is(x,"Quarter Century Secret Rare"):allowed.Contains(RarityV013.Slot(x.Rarity)))).ToArray();}
        if(h.Kind=="world5"&&!source.Any(p=>Is(p,"Prismatic Secret Rare")))allowed.Add("Secret Rare");
        return source.Where(x=>allowed.Contains(RarityV013.Slot(x.Rarity))).ToArray();}
    static int Number(Pull p){var m=Regex.Match(p.Code,@"-EN(\d+)$",RegexOptions.IgnoreCase);return m.Success&&int.TryParse(m.Groups[1].Value,out var n)?n:-1;}
    static bool Nostalgia(Pull p)=>Number(p)>=(p.Code.StartsWith("RA03-",StringComparison.OrdinalIgnoreCase)?79:106);
    static bool Emblem(Pull p)=>Number(p)>=48&&Number(p)<=98;
    static bool CharmVariant(Pull x)=>x.Card.Name.StartsWith("Familiar-Possessed - ",StringComparison.OrdinalIgnoreCase)&&Is(x,"Ultra Rare");
    static Pull[] OnePack(string kind,Pull[] source,Random rng,bool sample){var slots=Slots(kind);
        if(kind=="world5"&&!source.Any(p=>Is(p,"Prismatic Secret Rare")))slots[0]="Secret Rare";
        if(kind=="bonanza"&&(!source.Any(p=>Nostalgia(p)&&Is(p,"Platinum Secret Rare"))||sample&&source.Any(p=>Nostalgia(p)&&Is(p,"Quarter Century Secret Rare"))&&rng.NextDouble()<.25))slots[0]="Quarter Century Secret Rare";if(sample){if(kind is "ra01" or "ra02" or "bonanza"){for(int i=kind=="bonanza"?1:0;i<slots.Length;i++){string[] upgrades=Upgrades(slots[i]);double chance=slots[i]=="Secret Rare"?.25:1.0/6;var eligible=upgrades.Where(r=>source.Any(p=>Is(p,r)&&(kind!="bonanza"||!Nostalgia(p)))).ToArray();if(eligible.Length>0&&rng.NextDouble()<chance)slots[i]=eligible[rng.Next(eligible.Length)];}}else if(VariableOdds(kind).Length>0)slots[0]=Variable(kind,source,rng);}var used=new HashSet<int>();var result=new List<Pull>();
        // Randomize within each actual rarity, not across the whole pool.
        foreach(var rarity in slots){var slotIndex=result.Count;var choices=source.Where(p=>Is(p,rarity)&&!used.Contains(p.Card.Id)&&(kind!="bonanza"||Number(p)>0&&Nostalgia(p)==(slotIndex==0))&&(kind!="mayhem"||slotIndex==0||Emblem(p)==(slotIndex==1))).GroupBy(p=>p.Card.Id).Select(g=>g.First()).ToArray();if(choices.Length==0)throw new Exception("Pool incompleto: "+rarity);var pick=RarityV013.Weighted(choices,rng);result.Add(pick);used.Add(pick.Card.Id);}return result.ToArray();}
    static bool IsStarterBonus(Pull p)=>Regex.IsMatch(p.Code,@"^YS1[34]-EN[AV]\d+$",RegexOptions.IgnoreCase);
    static Pull[] StarterPacks(HistoricalProduct h,Pull[] source,Random rng){
        var bonus=source.Where(IsStarterBonus).DistinctBy(x=>x.Card.Id).ToArray();
        var guaranteed=h.Code=="YS13"?new[]{"Number C39: Utopia Ray V","Rank-Up-Magic Limited Barian's Force"}:new[]{"Odd-Eyes Dragon","Dark Hole"};
        var fixedBonus=guaranteed.Select(name=>bonus.SingleOrDefault(p=>p.Card.Name.Equals(name,StringComparison.OrdinalIgnoreCase))??throw new Exception("Bônus obrigatório ausente: "+name)).ToArray();
        if(bonus.Length!=15)throw new Exception("Pool de bônus deve ter 15 cartas, encontrado: "+bonus.Length);
        var result=new List<Pull>();foreach(var b in fixedBonus){result.Add(b);var pool=bonus.Where(p=>!fixedBonus.Any(x=>x.Card.Id==p.Card.Id)).ToList();for(int i=0;i<4;i++){int j=rng.Next(pool.Count);result.Add(pool[j]);pool.RemoveAt(j);}}return result.ToArray();}
    public static Pull[] Deck(HistoricalProduct h,Pull[] source,bool includeBonus,Random rng){
        var baseRows=h.Kind=="starterplus"?source.Where(x=>!IsStarterBonus(x)).ToArray():h.Kind=="charmdeck"?source.Where(x=>!CharmVariant(x)).ToArray():h.Bonus==""?source:source.Where(x=>!BonusRarity(x,h.Bonus)).ToArray();
        var rows=new List<Pull>();
        foreach(var group in baseRows.GroupBy(p=>p.Code,StringComparer.OrdinalIgnoreCase)){
            var distinct=group.DistinctBy(x=>(x.Card.Id,x.Rarity)).ToArray();if(distinct.Length==2&&(h.Code is "YSYR" or "YSKR")&&distinct.Select(x=>x.Card.Id).Distinct().Count()==1&&distinct.Any(x=>Is(x,"Common"))&&distinct.Any(x=>Is(x,"Ultimate Rare"))){rows.AddRange(distinct);continue;}if(distinct.Length!=1)throw new Exception("Impressão ambígua: "+group.Key);rows.Add(distinct[0]);}
        foreach(var extra in h.ExtraCopies){var matches=rows.Where(x=>(x.Card.Name.Equals(extra.Key,StringComparison.OrdinalIgnoreCase)||x.Code.Equals(extra.Key,StringComparison.OrdinalIgnoreCase))).ToArray();if(matches.Length!=1)throw new Exception("Cópia fixa ausente/ambígua: "+extra.Key);for(int i=0;i<extra.Value;i++)rows.Add(matches[0]);}
        int expected=h.Count-(h.Kind=="starterplus"?10:h.Bonus!=""||h.Kind=="charmdeck"?1:0);if(rows.Count!=expected||rows.GroupBy(x=>x.Card.Id).Any(g=>g.Count()>3))throw new Exception("Deck incompleto: "+rows.Count+"/"+expected+" cartas fixas.");
        if(h.Bonus!=""){
            var ids=rows.Select(x=>x.Card.Id).ToHashSet();var possible=source.Where(p=>ids.Contains(p.Card.Id)&&Is(p,"Secret Rare")).DistinctBy(x=>x.Card.Id).ToArray();if(possible.Length==0)throw new Exception("Pool da carta bônus ausente.");
            if(includeBonus){var bonus=possible[rng.Next(possible.Length)];var upgrades=source.Where(p=>p.Card.Id==bonus.Card.Id&&Is(p,h.Bonus)).ToArray();if(upgrades.Length>0&&rng.NextDouble()<.02)bonus=upgrades[rng.Next(upgrades.Length)];rows.Add(bonus);}}
        if(h.Kind=="charmdeck"){
            var variants=source.Where(CharmVariant).Where(x=>rows.Any(y=>y.Card.Id==x.Card.Id&&y.Code==x.Code)).DistinctBy(x=>x.Card.Id).ToArray();if(variants.Length!=4)throw new Exception("Quatro artes bônus de Spirit Charmers não verificadas.");if(includeBonus){var v=variants[rng.Next(variants.Length)];rows.Add(v);}}
        if(h.Kind=="starterplus"){var bonus=StarterPacks(h,source,rng);if(includeBonus)rows.AddRange(bonus);}
        return rows.ToArray();}
    public static Pull[] Draw(HistoricalProduct h,Pull[] source,Random rng,bool sample=true){if(FixedKind(h.Kind))return Deck(h,source,true,rng);
        var all=new List<Pull>();int packs=h.Kind.StartsWith("tin",StringComparison.Ordinal)?3:1;
        for(int i=0;i<packs;i++){Pull[]? found=null;for(int tryNo=0;tryNo<32;tryNo++){try{found=OnePack(h.Kind,source,rng,sample);break;}catch(InvalidOperationException){}catch(Exception){if(tryNo==31)throw;}}all.AddRange(found??throw new Exception("Pool insuficiente."));}
        if(all.Count!=h.Count)throw new Exception("Quantidade incompatível com a receita.");return all.ToArray();}
    public static string Description(HistoricalProduct h)=>h.Kind switch{
        "starterplus"=>"Deck fixo completo + dois pacotes de 5, cada um com carta bônus garantida; outras quatro por sorteio uniforme estimado",
        "charmdeck"=>"41 cartas fixas + 1 de 4 Familiar-Possessed Ultra Rare com arte alternativa (sem tokens)",
        "deck"=>"Deck fechado • conteúdo fixo por código de impressão e cópias verificadas",
        "bonusdeck"=>"50 cartas fixas + 1 repetição bônus (chance de upgrade estimada)",
        "bonanza"=>"1 Platinum/Quarter Century do pool nostálgico + 1 Super, 2 Ultra, 1 Secret do pool principal; upgrades estimados",
        "mayhem"=>"1 Secret (chance de Starlight estimada), 1 Ultra temática, 3 Ultra regulares",
        "ra01" or "ra02"=>string.Join(" + ",Slots(h.Kind).GroupBy(x=>x).Select(g=>$"{g.Count()} {g.Key}"))+" • cada Secret: 25% upgrade; cada Ultra: 1/6 upgrade; divisão entre raridades estimada",
        _=>string.Join(" + ",Slots(h.Kind).GroupBy(x=>x).Select(g=>$"{g.Count()} {g.Key}"))+(h.Kind.StartsWith("tin")?" por pacote × 3":h.Kind is "rare7" or "ld5" or "duelist" or "legend5"?" • upgrades quando impressos no conjunto; taxas estimadas":"")};
    public static void SelfTest(string config){var cfg=ExpansionConfig.Read(config);if(cfg.Products.Count<90||cfg.Products.Max(x=>x.Year)!=2026)throw new Exception("Expansão incompleta.");
        Pull[] Make(string r,int start,int n)=>Enumerable.Range(start,n).Select(i=>new Pull(new Card{Id=i,Name="Carta "+i},"T-EN"+i.ToString("000"),r)).ToArray();
        var source=Make("Rare",1,20).Concat(Make("Super Rare",100,10)).Concat(Make("Ultra Rare",200,10)).Concat(Make("Common",300,30)).Concat(Make("Secret Rare",400,10)).Concat(Make("Prismatic Secret Rare",500,10)).Concat(Make("Starlight Rare",600,10)).Concat(Make("Gold Rare",700,15)).Concat(Make("Quarter Century Secret Rare",800,10)).ToArray();
        foreach(var k in new[]{"arsenal","legend5","rare7","ld5","duelist","tin18","tin13","tin24","gold25","ra01","ra02"}){int n=Slots(k).Length*(k.StartsWith("tin")?3:1);var h=new HistoricalProduct{Kind=k,Count=n};for(int i=0;i<50;i++){var drawn=Draw(h,source,new Random(i));if(drawn.Length!=n)throw new Exception("Falha no perfil "+k);}}
        var fixedRows=Make("Common",1,39);var deck=new HistoricalProduct{Kind="deck",Count=40,ExtraCopies=new(){{"Carta 1",1}}};if(Deck(deck,fixedRows,true,new Random(1)).Count(x=>x.Card.Id==1)!=2)throw new Exception("Cópias fixas.");
        bool blocked=false;try{Deck(deck,fixedRows.Skip(1).ToArray(),true,new Random(1));}catch{blocked=true;}if(!blocked)throw new Exception("Deck parcial vendido.");
        var baseDeck=Make("Ultra Rare",1,50);var bonusDeck=new HistoricalProduct{Kind="bonusdeck",Count=51,Bonus="Starlight Rare"};var complete=baseDeck.Append(new Pull(baseDeck[0].Card,"T-EN001","Secret Rare")).ToArray();if(Deck(bonusDeck,complete,true,new Random(0)).Length!=51||Deck(bonusDeck,complete,false,new Random(0)).Length!=50)throw new Exception("Carta bônus.");
    }
}
public partial class Campaign {
    ExpansionConfig expansion=new();
    readonly Dictionary<string,Pull[]> expansionPools=new(StringComparer.Ordinal);
    readonly HashSet<string> expansionIds=new(StringComparer.Ordinal);
    void ReadExpansion(){expansion=ExpansionConfig.Read(Path.Combine(ShopRoot,"historical_expansion.json"));foreach(var g in expansion.MuseumGroups)if(!historical.Groups.Any(x=>x.Id==g.Id))historical.Groups.Add(g);}
    static string ExpansionId(Product p)=>p.Name.StartsWith("Shonen Jump",StringComparison.OrdinalIgnoreCase)?Regex.Replace(p.Name.ToLowerInvariant(),@"[^a-z0-9]+","-").Trim('-'):"exp-"+p.Code.ToLowerInvariant()+"-"+Key(p.Name).ToLowerInvariant();
    static string EraGroup(int y)=>y<=2013?"ZEXAL":y<=2016?"ARCV":y<=2019?"VRAINS":"MODERN";
    static bool MatchExpansion(Product p,ExpansionEntry e)=>p.Code.Equals(e.Code,StringComparison.OrdinalIgnoreCase)&&Key(p.Name).Contains(Key(e.Name),StringComparison.Ordinal)&&ValidDate(p.Date,out var d)&&d.Year==e.Year&&!SeparateFormat(p.Name)&&(!IsBoosterVariant(p.Name)||e.Kind.StartsWith("tin")||e.Kind is "ra01" or "ra02" or "bonanza")&&!p.Name.Contains("Special Edition",StringComparison.OrdinalIgnoreCase)&&!p.Name.Contains("bonus",StringComparison.OrdinalIgnoreCase)&&!p.Name.Contains("Power-Up",StringComparison.OrdinalIgnoreCase);
    static bool IsExpansionPromo(Product p){var n=p.Name;return Regex.IsMatch(n,@"^Yu-Gi-Oh!\s+(?:GX|5D['’]s|ZEXAL|ARC-V|OCG Structures)\s+Volume\s+\d+\s+promotional card$",RegexOptions.IgnoreCase)||Regex.IsMatch(n,@"^Shonen Jump\s+Vol\.\s*\d+,\s*Issue\s*\d+\s+promotional card$",RegexOptions.IgnoreCase);}
    void RefreshExpansion(){
        historical.Products.RemoveAll(x=>expansionIds.Contains(x.Id));expansionIds.Clear();expansionPools.Clear();if(rarityVersion==0||state.Region!="tcg")return;
        // Index only exact set names, preserve the physical print codes for sealed decks.
        var bySet=allCards.SelectMany(c=>c.Prints.Select(pr=>(Card:c,Print:pr))).GroupBy(x=>Key(x.Print.SetName)).ToDictionary(g=>g.Key,g=>g.ToArray());
        Pull[] Raw(Product p,bool bonus=false,bool starterplus=false){var keys=new List<string>{Key(p.Name)};if(bonus){foreach(var other in products.Where(x=>x.Code.Equals(p.Code,StringComparison.OrdinalIgnoreCase)&&x.Date==p.Date&&Key(x.Name).StartsWith(Key(p.Name),StringComparison.Ordinal)&&x.Name.Contains("bonus",StringComparison.OrdinalIgnoreCase)))keys.Add(Key(other.Name));}
            var items=keys.Distinct().Where(bySet.ContainsKey).SelectMany(k=>bySet[k]);if(starterplus)items=items.Concat(bySet.Values.SelectMany(x=>x).Where(x=>x.Print.Code.StartsWith(p.Code+"-",StringComparison.OrdinalIgnoreCase)&&IsPowerUp(x.Print.SetName)&&Regex.IsMatch(x.Print.Code,@"-EN[AV]\d+$",RegexOptions.IgnoreCase)));
            return items.Where(x=>x.Print.Code.StartsWith(p.Code+"-",StringComparison.OrdinalIgnoreCase)).Select(x=>RarityV013.From(x.Card,x.Print)).DistinctBy(x=>(x.Card.Id,x.Code,x.Rarity)).ToArray();}
        static bool IsPowerUp(string s)=>s.Contains("Power-Up",StringComparison.OrdinalIgnoreCase)||s.Contains("Power Up",StringComparison.OrdinalIgnoreCase);
        var report=new List<string>{"Catálogo de expansão 2002–2026 • diagnóstico do último catálogo carregado","Só produtos com receita e cartas verificáveis entram na loja. Datas vêm do catálogo TCG; taxas variáveis são estimadas."};
        foreach(var e in expansion.Products){var matches=products.Where(p=>MatchExpansion(p,e)).GroupBy(p=>Key(p.Name)).Select(g=>g.OrderBy(p=>p.Date).First()).ToArray();if(matches.Length!=1){report.Add($"PENDENTE | {e.Year} | {e.Code} | {e.Name} | conjunto ausente/ambíguo");continue;}var pr=matches[0];var id=ExpansionId(pr);if(historical.Products.Any(x=>x.Id==id||x.Code==pr.Code&&Key(x.Name)==Key(pr.Name)))continue;
            var h=new HistoricalProduct{Id=id,Name=pr.Name,Title=pr.Name,Code=pr.Code,Date=pr.Date,Kind=e.Kind,Count=e.Count,Boxes=e.Boxes,Price=e.Price,ExtraCopies=e.ExtraCopies,Bonus=e.Bonus,Expansion=true};
            var raw=Raw(pr,e.Kind=="bonusdeck",e.Kind=="starterplus");if(ExpansionRules.FixedKind(e.Kind))raw=raw.Where(x=>!x.Card.Type.Contains("Token",StringComparison.OrdinalIgnoreCase)&&Regex.IsMatch(x.Code,@"^[A-Z0-9]+-EN(?:[ABFLV])?[0-9]+$",RegexOptions.IgnoreCase)).ToArray();try{var sample=ExpansionRules.Draw(h,raw,new Random(13),false);if(ExpansionRules.FixedKind(h.Kind)){var fixedDeck=ExpansionRules.Deck(h,raw,false,new Random(13));int main=fixedDeck.Count(p=>!ExtraCard(p.Card));if(main<20||main>60||fixedDeck.Length-main>15)throw new Exception("Main/Extra incompatível.");}if(raw.Any(p=>!ValidDate(p.Card.FirstTcg,out var d)||d>DateTime.ParseExact(pr.Date,"yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture)))throw new Exception("Carta fora da data.");
                historical.Products.Add(h);expansionIds.Add(id);expansionPools[id]=raw;report.Add($"OK | {pr.Date} | {pr.Code} | {pr.Name}");}catch(Exception ex){report.Add($"PENDENTE | {pr.Date} | {pr.Code} | {pr.Name} | {ex.Message}");}}
        foreach(var pr in products.Where(p=>ValidDate(p.Date,out var d)&&d.Year>=2011&&d.Year<=2026&&d<=DateTime.Today&&IsExpansionPromo(p)).OrderBy(p=>p.Date)){
            var id=ExpansionId(pr);if(expansionIds.Contains(id)||historical.Products.Any(x=>Key(x.Name)==Key(pr.Name)&&x.Code==pr.Code))continue;var raw=Raw(pr);var distinct=raw.DistinctBy(x=>x.Card.Id).ToArray();if(distinct.Length!=1||raw.Any(x=>!ValidDate(x.Card.FirstTcg,out var d)||d>DateTime.ParseExact(pr.Date,"yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture))||raw.Select(x=>x.Rarity).Distinct().Count()!=1){report.Add("PENDENTE | "+pr.Name+" | promoção não unívoca");continue;}
            var y=DateTime.ParseExact(pr.Date,"yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture).Year;var h=new HistoricalProduct{Id=id,Name=pr.Name,Title=Regex.Replace(pr.Name,@"\s+promotional card$","",RegexOptions.IgnoreCase),Code=pr.Code,Date=pr.Date,Kind="fixed",Count=1,PoolSize=1,Price=pr.Name.StartsWith("Shonen",StringComparison.OrdinalIgnoreCase)?50:80,Group=EraGroup(y),Expansion=true};historical.Products.Add(h);expansionIds.Add(id);expansionPools[id]=raw;report.Add("OK | "+pr.Date+" | "+pr.Name);}
        var covered=historical.Products.Select(h=>(Key(h.Name),h.Code.ToUpperInvariant())).ToHashSet();
        foreach(var pr in products.Where(p=>ValidDate(p.Date,out var d)&&d.Year>=2002&&d.Year<=2026&&!SeparateFormat(p.Name)).OrderBy(p=>p.Date)){
            if(covered.Contains((Key(pr.Name),pr.Code.ToUpperInvariant()))||expansion.Products.Any(e=>MatchExpansion(pr,e))||shop.CoreBoosterCodes.Contains(pr.Code,StringComparer.OrdinalIgnoreCase)&&!IsBoosterVariant(pr.Name))continue;
            if(Regex.IsMatch(pr.Name,@"booster|pack|structure deck|starter deck|chronicles deck|rarity collection|quarter century|battles of legend|legendary duelist|hidden arsenal",RegexOptions.IgnoreCase)&&!Regex.IsMatch(pr.Name,@"tournament|sneak peek|participation|promotional|prize|subscription|OTS |demo",RegexOptions.IgnoreCase))report.Add($"SEM RECEITA | {pr.Date} | {pr.Code} | {pr.Name}");}
        try{File.WriteAllLines(Path.Combine(Home,"catalogo-expansao-2010-2026.txt"),report);}catch{}
    }
    Pull[] ExpansionRows(HistoricalProduct h,bool current=true)=>expansionPools.TryGetValue(h.Id,out var rows)?(current?rows.Where(x=>byId.ContainsKey(x.Card.Id)).ToArray():rows):Array.Empty<Pull>();
    bool ExpansionAvailable(HistoricalProduct h,Pull[] rows){try{ExpansionRules.Draw(h,rows,new Random(1),false);return true;}catch{return false;}}
}
