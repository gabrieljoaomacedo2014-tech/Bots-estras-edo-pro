using System.Collections.Generic;
using System.Linq;
using YGOSharp.OCGWrapper;
using YGOSharp.OCGWrapper.Enums;

namespace WindBot.Game.AI.Decks
{
    // Dynamically registered by DecksManager; no individual class per rival.
    public sealed class CampaignExecutor : DefaultExecutor
    {
        public CampaignExecutor(GameAI ai,Duel duel) : base(ai,duel) { }
        public override bool OnSelectHand() { return !AI.CampaignPilot.GoSecond; }
        public override IList<ClientCard> OnSelectCard(IList<ClientCard> cards,int min,int max,long hint,bool cancelable)
        {
            if(AI.HaveSelectedCards()) return null;
            return AI.CampaignSelect(cards,min,max,hint,cancelable);
        }
        public override CardPosition OnSelectPosition(int cardId,IList<CardPosition> positions)
        {
            var data=NamedCard.Get(cardId);
            var preferred=data!=null && data.Attack<1000 && data.Defense>data.Attack?CardPosition.FaceUpDefence:CardPosition.FaceUpAttack;
            return positions.Contains(preferred)?preferred:(CardPosition)0;
        }
        public override BattlePhaseAction OnBattle(IList<ClientCard> attackers,IList<ClientCard> defenders)
        {
            var direct=attackers.Where(c=>c.CanDirectAttack && c.Attack>0).OrderByDescending(c=>c.Attack).FirstOrDefault();
            if(direct!=null && (direct.Attack>=Enemy.LifePoints || direct.HasType(CardType.Toon) || direct.Name=="Yata-Garasu")) return AI.Attack(direct,null);
            return null;
        }
        public override BattlePhaseAction OnSelectAttackTarget(ClientCard attacker,IList<ClientCard> defenders)
        {
            if(attacker.Name=="Amazoness Swords Woman") {
                var target=defenders.Where(c=>c.IsFaceup() && c.IsAttack() && c.Attack>attacker.Attack).OrderByDescending(c=>c.Attack).FirstOrDefault();
                if(target!=null && (target.Attack-attacker.Attack>=Enemy.LifePoints || target.Attack-attacker.Attack>=1000)) return AI.Attack(attacker,target);
            }
            return base.OnSelectAttackTarget(attacker,defenders);
        }
    }
}
