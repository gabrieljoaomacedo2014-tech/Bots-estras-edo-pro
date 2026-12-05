using System.Text.Json;
public static class V013Tests {
    static void Check(bool ok,string msg){if(!ok)throw new Exception("V013: "+msg);}
    public static void Run(){
        Pull[] Make(string r,int start,int n)=>Enumerable.Range(start,n).Select(i=>new Pull(new Card{Id=i,Name="Carta "+i},"TEST-EN"+i.ToString("000"),r)).ToArray();
        var common=Make("Common",1,30);var rare=Make("Rare",100,10);var sr=Make("Super Rare",200,10);var ur=Make("Ultra Rare",300,10);var scr=Make("Secret Rare",400,10);
        var source=common.Concat(rare).Concat(sr).Concat(ur).Concat(scr).ToArray();
        var profile=new RarityProfile{Commons=7,Rares=1,Fallback="Common",Odds=new(){{"Super Rare",.2},{"Ultra Rare",.0833},{"Secret Rare",.0417}}};
        var rng=new Random(102);int high=0;for(int i=0;i<4000;i++){var pack=RarityDraw.Pack(source,profile,rng);Check(pack.Length==9&&pack.Select(x=>x.Card.Id).Distinct().Count()==9,"slots");if(RarityV013.Tier(pack[^1].Rarity)>=2)high++;}Check(Math.Abs(high/4000d-.325)<.045,"frequência natural de SR+");
        var low=common.Take(8).Append(rare[0]).ToArray();var ctr=new PityCounter();var config=new PityConfig();int[] last={0,0,0,0,0};
        for(int i=1;i<=120;i++){var pack=PityRules.Apply(low,source,ctr,config,rng,_=>0,8);Check(pack.Length==9&&pack.Take(8).SequenceEqual(low.Take(8)),"garantia substitui apenas um slot");int tier=pack.Max(x=>RarityV013.Tier(x.Rarity));for(int t=2;t<=4;t++){if(tier>=t)last[t]=i;Check(i-last[t]<config.Limit(t),"limite de garantia "+t);}}
        var saved=new SaveData();saved.Pity["teste"]=ctr;var reopened=JsonSerializer.Deserialize<SaveData>(JsonSerializer.Serialize(saved))!;Check(reopened.Pity["teste"].Secret==ctr.Secret&&reopened.Pity["teste"].Ultra==ctr.Ultra,"persistência");Check(JsonSerializer.Deserialize<SaveData>("{}")!.Pity.Count==0,"save antigo");
        var none=new PityCounter();for(int i=0;i<25;i++)Check(PityRules.Apply(low,common.Concat(rare).ToArray(),none,config,rng,_=>0,8).SequenceEqual(low),"não inventa raridade");
        var card=new Card{Id=999,MasterDuelRarity="UR",Prints=new(){new(){Code="A-EN001",SetName="A",Rarity="Common"},new(){Code="B-EN001",SetName="B",Rarity=""}}};RarityV013.Resolve(card);Check(card.Prints[0].Rarity=="Common"&&card.Prints[1].Rarity=="Ultra Rare"&&card.Prints[1].RaritySource=="Master Duel","TCG prioritário");
        var unknown=new Card{Prints=new(){new(){Code="Z-EN001"}}};RarityV013.Resolve(unknown);Check(unknown.Prints[0].Rarity==RarityV013.Unknown,"ausência não inventada");
        var two=sr.Take(2).ToArray();int chosen=0;for(int i=0;i<3000;i++)if(RarityV013.Weighted(two,rng,id=>id==two[0].Card.Id?0:3).Card.Id==two[0].Card.Id)chosen++;Check(Math.Abs(chosen/3000d-2d/3)<.045,"peso de proteção");
        var bonus=Enumerable.Range(1,15).Select(i=>new Pull(new Card{Id=1000+i,Name=i==1?"Number C39: Utopia Ray V":i==2?"Rank-Up-Magic Limited Barian's Force":"Bônus "+i},"YS13-ENV"+i.ToString("00"),"Common")).ToArray();var baseDeck=Make("Common",600,42);var starter=new HistoricalProduct{Kind="starterplus",Code="YS13",Count=52};var full=ExpansionRules.Draw(starter,baseDeck.Concat(bonus).ToArray(),rng);Check(full.Length==52&&full.Count(x=>x.Card.Id==1001)==1&&full.Count(x=>x.Card.Id==1002)==1,"starter com bônus");
        Check(ExpansionRules.Draw(new HistoricalProduct{Kind="mega9",Count=9},source,rng).Length==9,"Mega Pack");
    }
}
