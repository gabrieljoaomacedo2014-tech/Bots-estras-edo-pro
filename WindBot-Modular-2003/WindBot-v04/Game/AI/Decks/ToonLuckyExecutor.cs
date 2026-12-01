using System.Collections.Generic;
using System.Linq;
using YGOSharp.OCGWrapper.Enums;
using WindBot.Game;
using WindBot.Game.AI;

namespace WindBot.Game.AI.Decks
{
    [Deck("ToonLucky", "AI_ToonLucky", "Test")]
    public class ToonLuckyExecutor : DefaultExecutor
    {
        public ToonLuckyExecutor(GameAI ai, Duel duel) : base(ai, duel) { }
        public override bool OnSelectHand() { return true; }
        public override IList<ClientCard> OnSelectCard(IList<ClientCard> cards,int min,int max,long hint,bool cancelable)
        {
            if (AI.HaveSelectedCards()) return null;
            return AI.ToonSelectCards(cards,min,max,hint,cancelable);
        }
        public override BattlePhaseAction OnBattle(IList<ClientCard> attackers,IList<ClientCard> defenders)
        {
            var direct = attackers.Where(c=>c.CanDirectAttack && c.Attack > 0).OrderByDescending(c=>c.Attack).FirstOrDefault();
            if (direct != null) return AI.Attack(direct,null);
            return null;
        }
        public override CardPosition OnSelectPosition(int cardId,IList<CardPosition> positions)
        {
            var preferred = cardId == 72921536 ? CardPosition.FaceUpDefence : CardPosition.FaceUpAttack;
            return positions.Contains(preferred) ? preferred : (CardPosition)0;
        }
    }
}
