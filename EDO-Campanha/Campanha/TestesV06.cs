using System.Text;
using System.Text.Json;

public static class DurableSave {
    public static void Write(string path,string data){string tmp=path+".tmp";
        using(var fs=new FileStream(tmp,FileMode.Create,FileAccess.Write,FileShare.None)){byte[] bytes=Encoding.UTF8.GetBytes(data);fs.Write(bytes);fs.Flush(true);}
        if(File.Exists(path))File.Replace(tmp,path,path+".bak",true);else File.Move(tmp,path);
    }
}
public static class V06Tests {
    public static void Run(){var cfg=JsonSerializer.Deserialize<RaritySettings>(File.ReadAllText("raridades.json"))??throw new Exception("Config inválida");
        var rarities=new[]{"Common","Rare","Super Rare","Ultra Rare","Secret Rare","Ultimate Rare","Ghost Rare","Starlight Rare","Quarter Century Secret Rare"};
        var cards=rarities.SelectMany((r,i)=>Enumerable.Range(1,16).Select(j=>new Pull(new Card{Id=i*100+j,Name=r+j},"TEST-"+j,r))).ToArray();
        foreach(var kv in cfg.Profiles){var p=kv.Value;var rng=new Random(42);for(int i=0;i<1000;i++){var draws=RarityDraw.Pack(cards,p,rng);if(draws.Length!=9||draws.Select(x=>x.Card.Id).Distinct().Count()!=9||draws.Take(p.Commons).Any(x=>x.Rarity!="Common")||draws.Skip(p.Commons).Take(p.Rares).Any(x=>x.Rarity!="Rare")||!p.Odds.ContainsKey(draws[^1].Rarity)&&draws[^1].Rarity!=p.Fallback)throw new Exception("Falha no perfil "+kv.Key);}}
        var old=JsonSerializer.Deserialize<SaveData>("{\"Coins\":1110,\"Wins\":45,\"Owned\":{\"123\":2}}")!;if(old.Coins!=1110||old.Wins!=45||old.Owned[123]!=2||old.OwnedPrints.Count!=0)throw new Exception("Migração inválida");
        string dir=Path.Combine(Path.GetTempPath(),"EDO-v06-test-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(dir);try{string path=Path.Combine(dir,"save.json");DurableSave.Write(path,"primeiro");DurableSave.Write(path,"segundo");DurableSave.Write(path,"terceiro");if(File.ReadAllText(path)!="terceiro"||File.ReadAllText(path+".bak")!="segundo")throw new Exception("Falha no backup");}finally{Directory.Delete(dir,true);}
    }
}
