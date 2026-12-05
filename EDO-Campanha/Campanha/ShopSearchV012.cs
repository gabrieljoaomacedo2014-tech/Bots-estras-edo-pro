using System.Globalization;
using System.Text;

public static class ShopSearchV012 {
    public static readonly string[] Categories={"Todos","Boosters físicos","Boxes","Decks completos","Estruturais","Decks iniciais","Campanha","Colecionáveis","Tins"};
    public static string Normalize(string value)=>new string(value.Normalize(NormalizationForm.FormD).Where(char.IsLetterOrDigit).Select(char.ToUpperInvariant).ToArray());
    public static bool MatchCard(Pull p,string text){text=text.Trim();if(text=="")return true;
        if(int.TryParse(text,out var id))return p.Card.Id==id||p.Card.Arts.Contains(id);
        string key=Normalize(text);return key.Length>0&&(Normalize(p.Card.Name).Contains(key,StringComparison.Ordinal)||Normalize(p.Code).Contains(key,StringComparison.Ordinal));}
    public static bool MatchProduct(PackOption p,string text){var key=Normalize(text);return string.IsNullOrWhiteSpace(text)||key.Length>0&&(Normalize(p.Name).Contains(key,StringComparison.Ordinal)||Normalize(p.Product?.Code??"").Contains(key,StringComparison.Ordinal));}
    static bool IsStarter(PackOption p)=>p.Category==5&&(Normalize(p.Product?.Name??p.Name).Contains("STARTER")||(p.Product?.Code??"").StartsWith("YS",StringComparison.OrdinalIgnoreCase)||(p.Product?.Code??"").StartsWith("5DS",StringComparison.OrdinalIgnoreCase));
    public static bool MatchCategory(PackOption p,int i)=>i switch{1=>p.Category==4,2=>p.Category==6,3=>p.Category==5,4=>p.Category==5&&!IsStarter(p),5=>IsStarter(p),6=>p.Category<4,7=>p.Category==7&&!p.Name.StartsWith("Tin |",StringComparison.Ordinal),8=>p.Category==7&&p.Name.StartsWith("Tin |",StringComparison.Ordinal),_=>true};
    static void Check(bool ok,string msg){if(!ok)throw new Exception("v0.1.2: "+msg);}
    public static void SelfTest(){var a=new Pull(new Card{Id=123,Name="Dragão Branco",Arts=new(){456}},"TEST-EN001","Ultra Rare");
        Check(MatchCard(a,"dragao branco")&&MatchCard(a,"123")&&MatchCard(a,"456")&&MatchCard(a,"TEST-EN001")&&!MatchCard(a,"12")&&!MatchCard(a,"Mago"),"busca nome/ID/impressão");
        var pr=new Product{Code="SDX",Name="Structure Deck: Teste",Date="2012-01-01"};var deck=new PackOption("Deck completo | Teste",5,pr);var box=new PackOption("Box | Teste",6,pr);var booster=new PackOption("Booster | Teste",4,pr);
        Check(MatchCategory(deck,4)&&!MatchCategory(deck,5)&&MatchCategory(box,2)&&!MatchCategory(box,1)&&MatchCategory(booster,1)&&MatchProduct(deck,"SDX"),"categorias independentes");
        var starter=new PackOption("Deck completo | Teste",5,new Product{Name="Starter Deck: Teste",Code="YS99"});Check(MatchCategory(starter,5)&&!MatchCategory(starter,4),"starter separado");
        Pull[] Pool(string r,int start,int n)=>Enumerable.Range(start,n).Select(i=>new Pull(new Card{Id=i,Name="Carta "+i},"T-EN"+i,r)).ToArray();
        var src=Pool("Common",1,30).Concat(Pool("Rare",100,20)).Concat(Pool("Super Rare",200,20)).Concat(Pool("Ultra Rare",300,20)).Concat(Pool("Secret Rare",400,20)).Concat(Pool("Starfoil Rare",500,20)).Concat(Pool("Mosaic Rare",600,20)).Concat(Pool("Shatterfoil Rare",700,20)).Concat(Pool("Prismatic Secret Rare",800,20)).Concat(Pool("Platinum Secret Rare",900,20)).Concat(Pool("Quarter Century Secret Rare",1000,20)).ToArray();
        foreach(var k in new[]{"mega11","battle1","battle2","battle3","star3","shatter3","world5","foil9","ultra5"}){var h=new HistoricalProduct{Kind=k,Count=ExpansionRules.Slots(k).Length};var eligible=ExpansionRules.Possible(h,src).Select(x=>(x.Card.Id,x.Rarity)).ToHashSet();for(int seed=0;seed<40;seed++){var drawn=ExpansionRules.Draw(h,src,new Random(seed));Check(drawn.Length==h.Count&&drawn.All(x=>eligible.Contains((x.Card.Id,x.Rarity))),"receita/busca "+k);}}
        var main=Pool("Super Rare",2000,5).Concat(Pool("Ultra Rare",2010,5)).Concat(Pool("Secret Rare",2020,5)).Select((x,i)=>new Pull(x.Card,"RA03-EN"+(i+1).ToString("000"),x.Rarity));
        var nostalgia=Pool("Platinum Secret Rare",2100,5).Select((x,i)=>new Pull(x.Card,"RA03-EN"+(79+i).ToString("000"),x.Rarity));var bonanza=new HistoricalProduct{Kind="bonanza",Count=5};var mixed=main.Concat(nostalgia).ToArray();for(int i=0;i<20;i++){var draws=ExpansionRules.Draw(bonanza,mixed,new Random(i));Check(draws.Count(x=>x.Card.Id>=2100)==1,"pool nostalgia separado");}
        var battle=new HistoricalProduct{Kind="battle1",Count=5};Check(!ExpansionRules.Possible(battle,src).Any(x=>x.Rarity=="Ultra Rare"),"raridade que não sai não pode aparecer na busca");
    }
}
