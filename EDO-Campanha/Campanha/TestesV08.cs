using System.Text.Json;
public static class V08Tests {
    static void Check(bool b,string m){if(!b)throw new Exception("v0.8: "+m);}
    static void Reject(Action a){try{a();}catch{return;}throw new Exception("v0.8: ação inválida aceita");}
    public static void Run(){var cfg=MuseumRules.Read("historical_shop.json");Check(cfg.Products.Count>=70,"catálogo");
        var meal=cfg.Products.Single(x=>x.Code=="MP1");Check(meal.Count==2&&meal.Price==30,"lanche 2002");
        var meal2=cfg.Products.Single(x=>x.Code=="MDP2");Check(meal2.Count==3&&meal2.Price==40,"lanche 2006");
        var tf=cfg.Products.Single(x=>x.Code=="TF05");Check(tf.Count==3&&tf.Kind=="fixed","Tag Force 5");
        Pull[] Cards(int n,string rarity,int start=1)=>Enumerable.Range(start,n).Select(i=>new Pull(new Card{Id=i,Name="Carta "+i},"T-"+i,rarity)).ToArray();
        var h=new HistoricalProduct{Kind="arsenal",Count=5,PoolSize=8};var source=Cards(5,"Super Rare").Concat(Cards(3,"Secret Rare",6)).ToArray();
        for(int i=0;i<100;i++){var p=MuseumRules.Draw(h,source,new Random(i));Check(p.Length==5&&p.Count(x=>x.Rarity=="Secret Rare")==1&&p.Count(x=>x.Rarity=="Super Rare")==4&&p.Select(x=>x.Card.Id).Distinct().Count()==5,"Hidden Arsenal");}
        Reject(()=>MuseumRules.Draw(h,source.Take(7).ToArray(),new Random()));
        var hd=new HistoricalProduct{Kind="deck",Count=4,PoolSize=3,ExtraCopies=new(){{"Carta 1",1}}};var deck=MuseumRules.Draw(hd,Cards(3,"Common"),new Random());Check(deck.Length==4&&deck.Count(x=>x.Card.Id==1)==2,"deck com cópia repetida");
        var fixedP=MuseumRules.Draw(tf,Cards(3,"Super Rare"),new Random());Check(fixedP.Length==3,"promo fixa");Reject(()=>MuseumRules.Draw(tf,Cards(2,"Super Rare"),new Random()));
        var group=new MuseumGroup{Id="test",RewardId=12345};var small=new HistoricalConfig{Groups=new(){group},Products=new(){new HistoricalProduct{Id="item-a",Group="test"},new HistoricalProduct{Id="item-b",Group="test"}}};var save=new SaveData{Starter=true,Coins=99};var reward=new LegendaryDefinition{Id=12345,Name="TESTE",Source="museum",UnlockYear=2003};var date=new DateTime(2003,12,31);
        save.Collectibles.Add("item-a");save.Collectibles.Add("item-a");Check(save.Collectibles.Count==1&&!MuseumRules.Complete(save,small,group),"compra repetida");Reject(()=>MuseumRules.Claim(save,small,group,reward,date,true));save.Collectibles.Add("item-b");Check(MuseumRules.Complete(save,small,group),"coleção completa");Reject(()=>MuseumRules.Claim(save,small,group,reward,date,false));var before=JsonSerializer.Serialize(save);var result=MuseumRules.Claim(save,small,group,reward,date,true);Check(JsonSerializer.Serialize(save)==before&&result.Coins==99&&result.Owned[12345]==1&&result.MuseumRewards.Contains("test"),"resgate atômico");Reject(()=>MuseumRules.Claim(result,small,group,reward,date,true));Reject(()=>LegendaryRules.Craft(save,reward,new HashSet<int>(),new HashSet<int>{12345},date,true));
        var legacy=JsonSerializer.Deserialize<SaveData>("{\"Coins\":42,\"Owned\":{\"123\":1}}")!;Check(legacy.Coins==42&&legacy.Collectibles.Count==0&&legacy.Owned[123]==1,"save anterior");
    }
}
