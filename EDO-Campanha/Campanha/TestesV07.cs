using System.Text.Json;
public static class V07Tests {
    static void Check(bool ok,string msg){if(!ok)throw new Exception("v0.7: "+msg);}
    static void Reject(Action a,string msg){try{a();}catch(Exception){return;}throw new Exception("v0.7 deveria rejeitar: "+msg);}
    public static void Run(){
        var defs=LegendaryRules.Read("legendary_cards.json");Check(defs.Count>=3,"config inicial");
        Check(defs.Where(x=>x.Id==511600399||x.Id==511600398||x.Id==511600400).Count(x=>x.CraftCost==300)==3,"custo de 300 para os tres deuses");
        var d=defs.Single(x=>x.Id==511600399);var special=defs.Select(x=>x.Id).ToHashSet();var normal=new HashSet<int>{101,102,103,104,105};
        var date=new DateTime(2003,12,31);
        var s=new SaveData{Starter=true,Coins=1234,Wins=17,Owned=new(){{101,5},{102,7},{103,15},{104,3},{105,285},{999,100}}};
        s.OwnedPrints[101]=new(){{"A | Common",2},{"B | Secret Rare",3}};
        s.OwnedPrints[102]=new(){{"C | Common",4},{"D | Ultimate Rare",3}};
        s.OwnedPrints[105]=new(){{"E | Common",282},{"F | Ultra Rare",3}};
        Check(LegendaryRules.Excess(s,normal,special)==300,"excedentes e exclusão de ID desconhecido");
        var before=JsonSerializer.Serialize(s);var result=LegendaryRules.Craft(s,d,normal,special,date,true);
        Check(JsonSerializer.Serialize(s)==before,"save original alterado antes do commit");
        Check(result.Coins==1234&&result.Wins==17&&result.Owned[d.Id]==1&&result.Owned[999]==100,"saldo, histórico ou carta incorretos");
        Check(normal.All(x=>result.Owned[x]==3)&&LegendaryRules.Excess(result,normal,special)==0,"proteção das três cópias");
        Check(result.OwnedPrints[101].GetValueOrDefault("B | Secret Rare")==3&&result.OwnedPrints[102].GetValueOrDefault("D | Ultimate Rare")==3&&result.OwnedPrints[105].GetValueOrDefault("F | Ultra Rare")==3,"preservação das raridades altas");
        Check(result.OwnedPrints[d.Id]["FORJA | "+LegendaryRules.LegendaryRarity]==1,"raridade Legendary");
        Reject(()=>LegendaryRules.Craft(s,d,normal,special,date,false),"ID ausente");
        Reject(()=>LegendaryRules.Craft(s,d,normal,special,new DateTime(2002,12,31),true),"ano bloqueado");
        Reject(()=>LegendaryRules.Craft(result,defs.Single(x=>x.Id==511600400),normal,special,date,true),"saldo insuficiente");
        result.Owned[105]=303;Reject(()=>LegendaryRules.Craft(result,d,normal,special,date,true),"cópia lendária repetida");
        Check(LegendaryRules.DeckLimit(d,0,true)==0&&LegendaryRules.DeckLimit(d,1,true)==1&&LegendaryRules.DeckLimit(d,99,false)==1&&LegendaryRules.DeckLimit(null,99,true)==3,"limites de deck");
        s.Pending="duelo";Reject(()=>LegendaryRules.Craft(s,d,normal,special,date,true),"duelo em curso");s.Pending="";
        s.Owned[103]=14;Reject(()=>LegendaryRules.Craft(s,d,normal,special,date,true),"299 materiais");s.Owned[103]=15;
        s.OwnedPrints[103]=new(){{"X | Common",16}};Reject(()=>LegendaryRules.Craft(s,d,normal,special,date,true),"raridades inconsistentes");
        string dir=Path.Combine(Path.GetTempPath(),"EDO-v07-test-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(dir);
        try{var exp=Path.Combine(dir,"expansions");Directory.CreateDirectory(exp);File.Copy(Path.Combine("testes-v07","fixture.cdb"),Path.Combine(exp,"fixture.cdb"));
            var found=LegendaryLocalDb.Scan(dir,defs);Check(found.Count==2&&found[d.Id].Type=="Effect Monster"&&found[511600398].Type=="Fusion Monster"&&!found.ContainsKey(511600400),"consulta CDB e classificação do Extra Deck");
            string path=Path.Combine(dir,"save.json");DurableSave.Write(path,before);DurableSave.Write(path,JsonSerializer.Serialize(result));var read=JsonSerializer.Deserialize<SaveData>(File.ReadAllText(path))!;Check(read.Owned[d.Id]==1&&read.Coins==1234&&File.ReadAllText(path+".bak")==before,"save e backup do crafting");
        }finally{Directory.Delete(dir,true);}
    }
}
