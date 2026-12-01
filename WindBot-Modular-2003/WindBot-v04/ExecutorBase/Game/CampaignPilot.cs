using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using YGOSharp.OCGWrapper.Enums;
using WindBot.Game.AI;

namespace WindBot.Game
{
    [DataContract]
    public sealed class CampaignProfile
    {
        [DataMember] public string Id;
        [DataMember] public string Name;
        [DataMember] public string Strategy;
        [DataMember] public int Difficulty;
        [DataMember] public int Reward;
        [DataMember] public int[] Starters;
        [DataMember] public int[] SetMonsters;
        [DataMember] public int[] Bosses;
        [DataMember] public int[] Search;
        [DataMember] public int[] Setup;
        [DataMember] public int[] Hold;
        [DataMember] public bool InsectRace;
        [DataMember] public bool GoSecond;
        public static CampaignProfile Load(string path)
        {
            using(var stream = File.OpenRead(path)) return (CampaignProfile)new DataContractJsonSerializer(typeof(CampaignProfile)).ReadObject(stream);
        }
    }

    public partial class GameAI
    {
        public CampaignProfile CampaignPilot { get; set; }
        private readonly Dictionary<string,int> campaignUses = new Dictionary<string,int>();
        private int campaignFailures;
        private DateTime campaignRetry = DateTime.MinValue;
        private static bool Includes(int[] a,int id) { return a != null && a.Contains(id); }
        private static bool Ctype(ClientCard c,CardType type) { return c.HasType(type) || (c.Data != null && c.Data.HasType(type)); }
        private static int Cattack(ClientCard c) { return c.Location == CardLocation.MonsterZone ? c.Attack : (c.Data == null ? c.Attack : c.Data.Attack); }
        private static int Clevel(ClientCard c) { return c.Level > 0 ? c.Level : (c.Data == null ? 0 : c.Data.Level); }
        private string CampaignCard(ClientCard c,bool full)
        {
            if(c == null) return "none";
            if(c.Id == 0 || (c.Controller == 1 && (c.Location == CardLocation.Hand || c.Location == CardLocation.Deck || c.Location == CardLocation.Extra || (c.IsFacedown() && c.Location != CardLocation.Grave)))) return "unknown opponent card " + c.Location;
            string desc = c.Data == null ? "" : c.Data.Description ?? "";
            if(desc.Length > 850) desc = desc.Substring(0,850);
            return (c.Name ?? c.Id.ToString()) + " [owner side " + c.Controller + ", " + c.Location + ", " + (CardPosition)c.Position + ", ATK " + Cattack(c) + ", DEF " + (c.Location == CardLocation.MonsterZone || c.Data == null ? c.Defense : c.Data.Defense) + ", level " + Clevel(c) + "]" + (full ? ": " + desc : "");
        }
        private string CampaignState()
        {
            var b=Duel.Fields[0]; var e=Duel.Fields[1];
            return "Turn " + Duel.Turn + " phase " + Duel.Phase + " player " + Duel.Player + " (0=self). LP " + b.LifePoints + "/" + e.LifePoints + "; deck remaining " + b.Deck.Count + "; enemy hand count " + e.Hand.Count + "; own hand " + string.Join("; ",b.Hand.Select(c=>CampaignCard(c,false))) + "; own field " + string.Join("; ",b.GetMonsters().Concat(b.GetSpells()).Select(c=>CampaignCard(c,false))) + "; enemy field " + string.Join("; ",e.GetMonsters().Concat(e.GetSpells()).Select(c=>CampaignCard(c,false))) + "; own grave " + string.Join("; ",b.Graveyard.Take(15).Select(c=>CampaignCard(c,false))) + "; enemy grave " + string.Join("; ",e.Graveyard.Take(10).Select(c=>CampaignCard(c,false))) + "; last chain by " + Duel.LastChainPlayer + " " + CampaignCard(Duel.CurrentChain.LastOrDefault(),true);
        }
        public void CampaignLog(string message)
        {
            try { Log(LogLevel.Info,"[Campaign-Ollama] " + message); } catch { }
            try {
                string dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"WindBot-Campaign"); Directory.CreateDirectory(dir);
                File.AppendAllText(Path.Combine(dir,"decisions.log"),DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " " + CampaignPilot.Id + " " + message.Replace("\r"," ").Replace("\n"," ") + Environment.NewLine);
            } catch { }
        }
        public int CampaignChoose(string purpose,IList<string> options,int fallback)
        {
            if(options.Count == 0) return -1;
            fallback=Math.Max(0,Math.Min(fallback,options.Count-1));
            if(options.Count==1 || DateTime.UtcNow < campaignRetry) { CampaignLog("RULE " + purpose + " | " + options[fallback]); return fallback; }
            try {
                string prompt="You pilot a Yu-Gi-Oh deck. Return ONLY one listed integer index, no prose. Only legal actions listed. Do not invent actions. Keep resources, avoid needless self-destruction, protect LP, use lethal if possible. Do not activate traps pointlessly or chain to yourself without benefit. Deck strategy (Portuguese): " + CampaignPilot.Strategy + "\n" + CampaignState() + "\nTask: " + purpose + "\n" + string.Join("\n",options.Select((s,i)=>i+": "+s));
                var req=(System.Net.HttpWebRequest)System.Net.WebRequest.Create("http://127.0.0.1:11434/api/generate"); req.Method="POST"; req.Proxy=null; req.ContentType="application/json"; req.Timeout=15000; req.ReadWriteTimeout=15000;
                byte[] bytes; using(var m=new MemoryStream()) { new DataContractJsonSerializer(typeof(OllamaRequest)).WriteObject(m,new OllamaRequest { prompt=prompt,options=new OllamaOptions { num_predict=5,temperature=0.1 } }); bytes=m.ToArray(); }
                req.ContentLength=bytes.Length; using(var s=req.GetRequestStream()) s.Write(bytes,0,bytes.Length);
                using(var r=req.GetResponse()) using(var s=r.GetResponseStream()) {
                    var result=(OllamaResponse)new DataContractJsonSerializer(typeof(OllamaResponse)).ReadObject(s); int idx;
                    if(int.TryParse((result.response ?? "").Trim(),out idx) && idx>=0 && idx<options.Count) { campaignFailures=0; CampaignLog("AI " + purpose + " | " + idx + " | " + options[idx]); return idx; }
                    CampaignLog("FALLBACK invalid model answer");
                }
            } catch(Exception e) { CampaignLog("FALLBACK " + e.Message); }
            if(++campaignFailures>=2) { campaignRetry=DateTime.UtcNow.AddSeconds(45); campaignFailures=0; }
            CampaignLog("RULE " + purpose + " | " + options[fallback]); return fallback;
        }
        private string CampaignKey(ClientCard c,long desc) { return c.Id + ":" + c.Location + ":" + desc; }
        private void CampaignUsed(ClientCard c,long desc) { string k=CampaignKey(c,desc); int n; campaignUses.TryGetValue(k,out n); campaignUses[k]=n+1; }
        private int CampaignActivation(ClientCard c,long desc,bool chain)
        {
            if(c==null) return -1; int n; campaignUses.TryGetValue(CampaignKey(c,desc),out n); if(n>=3 || c.IsDisabled()) return -1;
            var b=Duel.Fields[0]; var e=Duel.Fields[1];
            bool enemyMonster=e.GetMonsters().Count>0, enemySpell=e.GetSpells().Count>0;
            string name=c.Name ?? "";
            if((name=="Mystical Space Typhoon" || name=="Harpie's Feather Duster") && !enemySpell) return -1;
            if(name=="Heavy Storm" && e.GetSpells().Count<=b.GetSpells().Count-(c.Location==CardLocation.SpellZone?1:0)) return -1;
            if(name=="Fissure" && !enemyMonster) return -1;
            if(name=="Dark Hole" && e.GetMonsters().Count<=b.GetMonsters().Count) return -1;
            if((name=="Waboku" || name=="Rush Recklessly" || name=="Limiter Removal" || name=="Amazoness Archers") && Duel.Phase!=DuelPhase.BattleStart && Duel.Phase!=DuelPhase.Battle && Duel.Phase!=DuelPhase.BattleStep && Duel.Phase!=DuelPhase.Damage && Duel.Phase!=DuelPhase.DamageCal) return -1;
            if(name=="Torrential Tribute" && e.GetMonsters().Count<=b.GetMonsters().Count) return -1;
            if(name=="Solemn Judgment" && (b.LifePoints<1600 || Duel.LastChainPlayer==0)) return -1;
            if(name=="Yata-Garasu") return 50;
            if(Ctype(c,CardType.Field) && b.GetSpells().Any(x=>x.IsFaceup() && x.Id==c.Id && x!=c)) return -1;
            if(!chain && Includes(CampaignPilot.Hold,c.Id)) return -1;
            if(chain && Duel.LastChainPlayer==0 && (Ctype(c,CardType.Trap)||Ctype(c,CardType.QuickPlay)) && !Includes(CampaignPilot.Setup,c.Id)) return 12;
            if(Includes(CampaignPilot.Setup,c.Id)) return 100-n*20;
            if(chain) return (Duel.LastChainPlayer==1?66:40)-n*12;
            return (Ctype(c,CardType.Trap)?48:78)-n*22;
        }
        private sealed class CampaignAction { public MainPhaseAction Action; public ClientCard Card; public long Desc; public int Score; public string Text; }
        private MainPhaseAction CampaignMain(MainPhase main)
        {
            var list=new List<CampaignAction>(); var b=Duel.Fields[0]; var e=Duel.Fields[1];
            for(int i=0;i<main.ActivableCards.Count;i++) {
                var c=main.ActivableCards[i]; long d=main.ActivableDescs[i]; int score=CampaignActivation(c,d,false);
                if(score>=0) list.Add(new CampaignAction{Card=c,Desc=d,Score=score,Text="activate "+CampaignCard(c,true)+" effect-id "+d,Action=new MainPhaseAction(MainPhaseAction.MainAction.Activate,c.ActionActivateIndex[d])});
            }
            foreach(var c in main.SummonableCards) {
                int score=50+Math.Max(0,Cattack(c))/100;
                if(Includes(CampaignPilot.Starters,c.Id)) score+=32;
                if(Includes(CampaignPilot.SetMonsters,c.Id)) score-=35;
                if(Includes(CampaignPilot.Bosses,c.Id)) score+=15;
                if(Clevel(c)>4) score-=12;
                if(c.Name=="Yata-Garasu" && (e.GetMonsters().Count>0 || e.Hand.Count>2)) score=5;
                list.Add(new CampaignAction{Card=c,Score=score,Text="normal summon "+CampaignCard(c,true),Action=new MainPhaseAction(MainPhaseAction.MainAction.Summon,c.ActionIndex)});
            }
            foreach(var c in main.MonsterSetableCards) {
                int score=Includes(CampaignPilot.SetMonsters,c.Id)?92:((b.GetMonsters().Count==0)?45:10);
                if(Clevel(c)>4) score-=28;
                list.Add(new CampaignAction{Card=c,Score=score,Text="set monster "+CampaignCard(c,true),Action=new MainPhaseAction(MainPhaseAction.MainAction.SetMonster,c.ActionIndex)});
            }
            foreach(var c in main.SpecialSummonableCards) list.Add(new CampaignAction{Card=c,Score=85+(Includes(CampaignPilot.Bosses,c.Id)?10:0),Text="special summon "+CampaignCard(c,true),Action=new MainPhaseAction(MainPhaseAction.MainAction.SpSummon,c.ActionIndex)});
            foreach(var c in main.SpellSetableCards.Where(c=>Ctype(c,CardType.Trap)||Ctype(c,CardType.QuickPlay))) list.Add(new CampaignAction{Card=c,Score=57,Text="set spell/trap "+CampaignCard(c,true),Action=new MainPhaseAction(MainPhaseAction.MainAction.SetSpell,c.ActionIndex)});
            foreach(var c in main.ReposableCards.Where(c=>(c.IsFacedown() && (Ctype(c,CardType.Flip) || Includes(CampaignPilot.SetMonsters,c.Id))) || (c.IsFaceup() && c.IsDefense() && c.Attack>=1500 && !Includes(CampaignPilot.SetMonsters,c.Id)))) list.Add(new CampaignAction{Card=c,Score=c.IsFacedown()?78:38,Text="flip summon / change to attack "+CampaignCard(c,false),Action=new MainPhaseAction(MainPhaseAction.MainAction.Repos,c.ActionIndex)});
            if(main.CanBattlePhase) list.Add(new CampaignAction{Score=b.HasAttackingMonster()?56:5,Text="enter battle phase",Action=new MainPhaseAction(MainPhaseAction.MainAction.ToBattlePhase)});
            if(main.CanEndPhase) list.Add(new CampaignAction{Score=15,Text="end turn",Action=new MainPhaseAction(MainPhaseAction.MainAction.ToEndPhase)});
            if(list.Count==0) return null;
            int best=list.Max(x=>x.Score); var choices=list.Where(x=>x.Score>=best-35).OrderByDescending(x=>x.Score).Take(6).ToList();
            var a=choices[CampaignChoose("main phase",choices.Select(x=>x.Text).ToList(),0)];
            if(a.Action.Action==MainPhaseAction.MainAction.Activate) CampaignUsed(a.Card,a.Desc); return a.Action;
        }
        private int CampaignChain(IList<ClientCard> cards,IList<long> descs,bool forced)
        {
            if(cards.Count==0) return -1;
            var ids=Enumerable.Range(0,cards.Count).Where(i=>CampaignActivation(cards[i],descs[i],true)>=0).OrderByDescending(i=>CampaignActivation(cards[i],descs[i],true)).Take(5).ToList();
            if(ids.Count==0) return forced?0:-1;
            var options=ids.Select(i=>"activate "+CampaignCard(cards[i],true)+" effect-id "+descs[i]).ToList();
            if(!forced) { ids.Add(-1); options.Add("pass / save effect"); }
            int fallback=(!forced && (Duel.LastChainPlayer==0 || CampaignActivation(cards[ids[0]],descs[ids[0]],true)<50))?ids.Count-1:0;
            int chosen=ids[CampaignChoose("chain response",options,fallback)]; if(chosen>=0) CampaignUsed(cards[chosen],descs[chosen]); return chosen;
        }
        private int CampaignTargetScore(ClientCard c,long hint)
        {
            if(c==null) return -999; int atk=Math.Max(0,Cattack(c));
            if(hint==HintMsg.Destroy||hint==HintMsg.Control||hint==HintMsg.Disable||hint==HintMsg.ReturnToHand||hint==HintMsg.Target||hint==HintMsg.Negate) return c.Controller==1?100+atk/100:10-atk/100;
            if(hint==HintMsg.Discard||hint==HintMsg.Release||hint==HintMsg.Tribute||hint==HintMsg.ToGrave) return (c.Controller==1?100:20)-atk/100-(Includes(CampaignPilot.Bosses,c.Id)?20:0);
            if(hint==HintMsg.SpSummon||hint==HintMsg.Summon) return 40+atk/100+(Includes(CampaignPilot.Bosses,c.Id)?35:0)+(Includes(CampaignPilot.Starters,c.Id)?15:0);
            if(hint==HintMsg.AddToHand) return 40+(Includes(CampaignPilot.Search,c.Id)?35:0)+(Includes(CampaignPilot.Setup,c.Id)?15:0)-(Duel.Fields[0].Hand.Any(x=>x.Id==c.Id)?30:0);
            return 30+atk/150;
        }
        public IList<ClientCard> CampaignSelect(IList<ClientCard> cards,int min,int max,long hint,bool cancelable)
        {
            if(cards.Count==0||max==0) return new List<ClientCard>();
            if(min>cards.Count||min>max) return null;
            if(hint==HintMsg.AttackTarget||hint==HintMsg.FusionMaterial||hint==HintMsg.SynchroMaterial||hint==HintMsg.XyzMaterial||hint==HintMsg.LinkMaterial) return null;
            var ranked=cards.OrderByDescending(c=>CampaignTargetScore(c,hint)).ToList();
            if(min==0 && cancelable) return new List<ClientCard>();
            if(min==1 && ranked.Count>1) { var choices=ranked.Take(7).ToList(); int i=CampaignChoose("select card; hint "+hint,choices.Select(c=>CampaignCard(c,true)).ToList(),0); return new List<ClientCard>{choices[i]}; }
            return ranked.Take(min).ToList();
        }
    }
}
