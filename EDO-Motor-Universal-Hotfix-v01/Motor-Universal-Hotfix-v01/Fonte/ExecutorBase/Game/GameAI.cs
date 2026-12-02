using System.Linq;
using System.Collections.Generic;
using WindBot.Game.AI;
using YGOSharp.OCGWrapper.Enums;

namespace WindBot.Game
{
    public enum LogLevel : int
    {
        Info,
        Debug,
        Error
    }
    public partial class GameAI
    {
        public Duel Duel { get; private set; }
        public Executor Executor { get; set; }

        public Dialogs _dialogs;
        private System.Action<string, int> _log;
        private System.Action _surrender;

        // record activated count to prevent infinite actions
        private Dictionary<int, int> _activatedCards;

        public void Log(LogLevel level, string message)
        {
            _log(message, (int)level);
        }

        public GameAI(Duel duel, string dialog, System.Action<string, bool> chat, System.Action<string, int> log, System.Action surrender, string path)
        {
            Duel = duel;
            _log = log;
            _surrender = surrender;
            _dialogs = new Dialogs(dialog, chat, path);
            _activatedCards = new Dictionary<int, int>();
        }

        private void CheckSurrender()
        {
            foreach (CardExecutor exec in Executor.Executors)
            {
                if (exec.Type == ExecutorType.Surrender && exec.Func())
                {
                    _dialogs.SendSurrender();
                    _surrender();
                }
            }
        }

        /// <summary>
        /// Called when the AI got the error message.
        /// </summary>
        public void OnRetry()
        {
            _dialogs.SendSorry();
        }

        public void OnDeckError(string card)
        {
            _dialogs.SendDeckSorry(card);
        }

        /// <summary>
        /// Called when the AI join the game.
        /// </summary>
        public void OnJoinGame()
        {
            _dialogs.SendWelcome();
        }

        /// <summary>
        /// Called when the duel starts.
        /// </summary>
        public void OnStart()
        {
            _dialogs.SendDuelStart();
            if (ToonMode) ToonLog("START Feelin Lucky - Toon | Qwen 2.5 7B");
            if (CampaignPilot != null) CampaignLog("START " + CampaignPilot.Name + " | Qwen 2.5 7B");
        }

        public void SendCustomChat(int index, params object[] opts)
        {
            _dialogs.SendCustomChat(index, opts);
        }

        /// <summary>
        /// Called when the AI do the rock-paper-scissors.
        /// </summary>
        /// <returns>1 for Scissors, 2 for Rock, 3 for Paper.</returns>
        public int OnRockPaperScissors()
        {
            return Executor.OnRockPaperScissors();
        }

        /// <summary>
        /// Called when the AI won the rock-paper-scissors.
        /// </summary>
        /// <returns>True if the AI should begin first, false otherwise.</returns>
        public bool OnSelectHand()
        {
            return Executor.OnSelectHand();
        }

        /// <summary>
        /// Called when any player draw card.
        /// </summary>
        public void OnDraw(int player)
        {
            Executor.OnDraw(player);
        }

        /// <summary>
        /// Called when it's a new turn.
        /// </summary>
        public void OnNewTurn()
        {
            _activatedCards.Clear();
            campaignUses.Clear();
            campaignEffectId=0;
            Executor.OnNewTurn();
        }

        /// <summary>
        /// Called when it's a new phase.
        /// </summary>
        public void OnNewPhase()
        {
            campaignEffectId=0;
            m_selector.Clear();
            m_position.Clear();
            m_selector_pointer = -1;
            m_materialSelector = null;
            m_materialSelectorHint = 0;
            m_option = -1;
            m_yesno = -1;
            m_announce = 0;

            m_place = 0;
            if (Duel.Player == 0 && Duel.Phase == DuelPhase.Draw)
            {
                _dialogs.SendNewTurn();
            }
            Executor.OnNewPhase();
            CheckSurrender();
        }
        public void OnMove(ClientCard card, int previousControler, int previousLocation, int currentControler, int currentLocation)
        {
            Executor.OnMove(card, previousControler, previousLocation, currentControler, currentLocation);
        }

        /// <summary>
        /// Called when the AI got attack directly.
        /// </summary>
        public void OnDirectAttack(ClientCard card)
        {
            _dialogs.SendOnDirectAttack(card.Name);
            CheckSurrender();
        }

        /// <summary>
        /// Called when a chain is executed.
        /// </summary>
        /// <param name="card">Card who is chained.</param>
        /// <param name="player">Player who is currently chaining.</param>
        public void OnChaining(ClientCard card, int player)
        {
            campaignEffectId=player==0 && card!=null?card.Id:0;
            Executor.OnChaining(player,card);
        }

        public void OnChainSolved(int chainIndex)
        {
            Executor.OnChainSolved(chainIndex);
        }

        /// <summary>
        /// Called when card is successfully special summoned.
        /// Used on monsters that can only special summoned once per turn.
        /// </summary>
        public void OnSpSummoned()
        {
            Executor.OnSpSummoned();
        }

        /// <summary>
        /// Called when a chain has been solved.
        /// </summary>
        public void OnChainEnd()
        {
            campaignEffectId=0;
            m_selector.Clear();
            m_selector_pointer = -1;
            Executor.OnChainEnd();
            CheckSurrender();
        }

        /// <summary>
        /// Called when a PlayerHint message is received (e.g. effect description add/remove hints).
        /// </summary>
        /// <param name="player">Player index</param>
        /// <param name="hintType">Hint type, see PlayerHintType (DescAdd=6, DescRemove=7)</param>
        /// <param name="description">Effect description id (peffect->description)</param>
        public void OnPlayerHint(int player, int hintType, ulong description)
        {
            Executor.OnPlayerHint(player, hintType, description);
        }

        /// <summary>
        /// Called when a zone hint is received.
        /// </summary>
        /// <param name="player">Player index.</param>
        /// <param name="zone">Zone data (hinted zones, bit field).</param>
        public void OnHintZone(int player, int zone)
        {
            Executor.OnHintZone(player, zone);
        }

        /// <summary>
        /// Called when receiving annouce
        /// </summary>
        /// <param name="player">Player who announce.</param>
        /// <param name="data">Annouced info.</param>
        public void OnReceivingAnnouce(int player, long data)
        {
            Executor.OnReceivingAnnouce(player, data);
        }

        /// <summary>
        /// Called when the AI has to do something during the battle phase.
        /// </summary>
        /// <param name="battle">Informations about usable cards.</param>
        /// <returns>A new BattlePhaseAction containing the action to do.</returns>
        public BattlePhaseAction OnSelectBattleCmd(BattlePhase battle)
        {
            if(CampaignPilot != null) {
                var ids=Enumerable.Range(0,battle.ActivableCards.Count).Where(i=>CampaignActivation(battle.ActivableCards[i],battle.ActivableDescs[i],true)>=0).Take(5).ToList();
                if(ids.Count>0) { var options=ids.Select(i=>"activate "+CampaignCard(battle.ActivableCards[i],true)).ToList(); options.Add("continue battle without activating"); int selectedBattleEffect=CampaignChoose("battle effects",options,options.Count-1);
                    if(selectedBattleEffect<ids.Count) { int i=ids[selectedBattleEffect]; CampaignUsed(battle.ActivableCards[i],battle.ActivableDescs[i]); return new BattlePhaseAction(BattlePhaseAction.BattleAction.Activate,battle.ActivableCards[i].ActionIndex); }
                }
            }
            foreach (CardExecutor exec in Executor.Executors)
            {
                if (exec.Type == ExecutorType.GoToMainPhase2 && battle.CanMainPhaseTwo && exec.Func()) // check if should enter main phase 2 directly
                {
                    return ToMainPhase2();
                }
                if (exec.Type == ExecutorType.GoToEndPhase && battle.CanEndPhase && exec.Func()) // check if should enter end phase directly
                {
                    return ToEndPhase();
                }
                for (int i = 0; i < battle.ActivableCards.Count; ++i)
                {
                    ClientCard card = battle.ActivableCards[i];
                    if (ShouldExecute(exec, card, ExecutorType.Activate, battle.ActivableDescs[i]))
                    {
                        _dialogs.SendChaining(card.Name);
                        return new BattlePhaseAction(BattlePhaseAction.BattleAction.Activate, card.ActionIndex);
                    }
                }
            }

            // Sort the attackers and defenders, make monster with higher attack go first.
            List<ClientCard> attackers = new List<ClientCard>(battle.AttackableCards);
            attackers.Sort(CardContainer.CompareCardAttack);
            attackers.Reverse();

            List<ClientCard> defenders = new List<ClientCard>(Duel.Fields[1].GetMonsters());
            defenders.Sort(CardContainer.CompareDefensePower);
            defenders.Reverse();

            // Let executor decide which card should attack first.
            ClientCard selected = Executor.OnSelectAttacker(attackers, defenders);
            if (selected != null && attackers.Contains(selected))
            {
                attackers.Remove(selected);
                attackers.Insert(0, selected);
            }

            // Check for the executor.
            BattlePhaseAction result = Executor.OnBattle(attackers, defenders);
            if (result != null)
                return result;

            if (attackers.Count == 0)
            {
                if (battle.CanMainPhaseTwo) return ToMainPhase2();
                else if (battle.CanEndPhase) return ToEndPhase();
            }

            if (defenders.Count == 0)
            {
                ClientCard attacker = attackers[attackers.Count - 1];
                return Attack(attacker, null);
            }
            else
            {
                for (int k = 0; k < attackers.Count; ++k)
                {
                    ClientCard attacker = attackers[k];
                    attacker.IsLastAttacker = (k == attackers.Count - 1);
                    result = Executor.OnSelectAttackTarget(attacker, defenders);
                    if (result != null)
                        return result;
                }
            }

            if (!battle.CanMainPhaseTwo && !battle.CanEndPhase)
                return Attack(attackers[0], (defenders.Count == 0) ? null : defenders[0]);

            return battle.CanMainPhaseTwo ? ToMainPhase2() : ToEndPhase();
        }

        /// <summary>
        /// Called when the AI has to select one or more cards.
        /// </summary>
        /// <param name="cards">List of available cards.</param>
        /// <param name="min">Minimal quantity.</param>
        /// <param name="max">Maximal quantity.</param>
        /// <param name="hint">The hint message of the select.</param>
        /// <param name="cancelable">True if you can return an empty list.</param>
        /// <returns>A new list containing the selected cards.</returns>
        public IList<ClientCard> OnSelectCard(IList<ClientCard> cards, int min, int max, long hint, bool cancelable)
        {
            // Check for the executor.
            IList<ClientCard> result = Executor.OnSelectCard(cards, min, max, hint, cancelable);
            if (result != null)
                return result;

            if (hint == HintMsg.SpSummon && min == 1 && max > min) // pendulum summon
            {
                result = Executor.OnSelectPendulumSummon(cards, max);
                if (result != null)
                    return result;
            }

            CardSelector selector = null;
            if (hint == HintMsg.FusionMaterial || hint == HintMsg.SynchroMaterial || hint == HintMsg.XyzMaterial || hint == HintMsg.LinkMaterial)
            {
                if (m_materialSelector != null)
                {
                    //Logger.DebugWriteLine("m_materialSelector");
                    selector = m_materialSelector;
                }
                else
                {
                    if (hint == HintMsg.FusionMaterial)
                        result = Executor.OnSelectFusionMaterial(cards, min, max);
                    if (hint == HintMsg.SynchroMaterial)
                        result = Executor.OnSelectSynchroMaterial(cards, 0, min, max);
                    if (hint == HintMsg.XyzMaterial)
                        result = Executor.OnSelectXyzMaterial(cards, min, max);
                    if (hint == HintMsg.LinkMaterial)
                        result = Executor.OnSelectLinkMaterial(cards, min, max);

                    if (result != null)
                        return result;

                    // Update the next selector.
                    selector = GetSelectedCards();
                }
            }
            else
            {
                // Update the next selector.
                if (m_materialSelector != null && hint == m_materialSelectorHint)
                {
                    //Logger.DebugWriteLine("m_materialSelector hint match");
                    selector = m_materialSelector;
                }
                else
                {
                    // Update the next selector.
                    selector = GetSelectedCards();
                }
            }

            // If we selected a card, use this card.
            if (selector != null)
                return selector.Select(cards, min, max);

            // Always select the first available cards and choose the minimum.
            IList<ClientCard> selected = new List<ClientCard>();

            if (hint == HintMsg.AttackTarget && cancelable) return selected;

            if (cards.Count >= min)
            {
                for (int i = 0; i < min; ++i)
                    selected.Add(cards[i]);
            }
            return selected;
        }

        /// <summary>
        /// Called when the AI can chain (activate) a card.
        /// </summary>
        /// <param name="cards">List of activable cards.</param>
        /// <param name="descs">List of effect descriptions.</param>
        /// <param name="forced">You can't return -1 if this param is true.</param>
        /// <param name="timing">Current hint timing</param>
        /// <returns>Index of the activated card or -1.</returns>
        public int OnSelectChain(IList<ClientCard> cards, IList<long> descs, bool forced, int timing = -1)
        {
            Executor.OnSelectChain(cards);
            if (ToonMode) return ToonChain(cards, descs, forced);
            if (CampaignPilot != null) return CampaignChain(cards, descs, forced);
            bool holdAsh = !forced && Duel.LastChainPlayer == 1 &&
                cards.Any(c => c != null && c.Id == 14558127) && OllamaHoldAsh();
            foreach (CardExecutor exec in Executor.Executors)
            {
                for (int i = 0; i < cards.Count; ++i)
                {
                    ClientCard card = cards[i];
                    if (holdAsh && card.Id == 14558127) continue;
                    if (ShouldExecute(exec, card, ExecutorType.Activate, descs[i]))
                    {
                        _dialogs.SendChaining(card.Name);
                        return i;
                    }
                }
            }
            // If we're forced to chain, we chain the first card. However don't do anything.
            return forced ? 0 : -1;
        }

        /// <summary>
        /// Called when the AI has to use one or more counters.
        /// </summary>
        /// <param name="type">Type of counter to use.</param>
        /// <param name="quantity">Quantity of counter to select.</param>
        /// <param name="cards">List of available cards.</param>
        /// <param name="counters">List of available counters.</param>
        /// <returns>List of used counters.</returns>
        public IList<int> OnSelectCounter(int type, int quantity, IList<ClientCard> cards, IList<int> counters)
        {
            // Always select the first available counters.
            int[] used = new int[counters.Count];
            int i = 0;
            while (quantity > 0)
            {
                if (counters[i] >= quantity)
                {
                    used[i] = quantity;
                    quantity = 0;
                }
                else
                {
                    used[i] = counters[i];
                    quantity -= counters[i];
                }
                i++;
            }
            return used;
        }

        /// <summary>
        /// Called when the AI has to sort cards.
        /// </summary>
        /// <param name="cards">Cards to sort.</param>
        /// <returns>List of sorted cards.</returns>
        public IList<ClientCard> OnCardSorting(IList<ClientCard> cards)
        {

            IList<ClientCard> result = Executor.OnCardSorting(cards);
            if (result != null)
                return result;
            result = new List<ClientCard>();
            // TODO: use selector
            result = cards.ToList();
            return result;
        }

        /// <summary>
        /// Called when the AI has to choose to activate or not an effect.
        /// </summary>
        /// <param name="card">Card to activate.</param>
        /// <returns>True for yes, false for no.</returns>
        public bool OnSelectEffectYn(ClientCard card, long desc)
        {
            if (CampaignPilot != null) {
                if(CampaignActivation(card,desc,true)<0) return false;
                bool use=CampaignChoose("optional effect",new List<string>{"activate " + CampaignCard(card,true)+" effect-id "+desc,"decline"},0)==0;
                if(use) CampaignUsed(card,desc); return use;
            }
            if (ToonMode) {
                if (ToonActivationScore(card, desc, Duel.CurrentChain.Count > 0) < 0) return false;
                bool yes = ToonChoose("optional effect", new List<string>{"activate " + ToonCard(card,true), "decline"}, 0) == 0;
                if (yes) ToonCountActivation(card);
                return yes;
            }
            foreach (CardExecutor exec in Executor.Executors)
            {
                if (ShouldExecute(exec, card, ExecutorType.Activate, desc))
                    return true;
            }
            return false;
        }

        /// <summary>
        /// Called when the AI has to do something during the main phase.
        /// </summary>
        /// <param name="main">A lot of informations about the available actions.</param>
        /// <returns>A new MainPhaseAction containing the action to do.</returns>
        public MainPhaseAction OnSelectIdleCmd(MainPhase main)
        {
            CheckSurrender();
            if (ToonMode) { var action = ToonMain(main); if (action != null) return action; }
            if (CampaignPilot != null) { var action=CampaignMain(main); if(action!=null) return action; }
            foreach (CardExecutor exec in Executor.Executors)
            {
                if (exec.Type == ExecutorType.GoToEndPhase && main.CanEndPhase && exec.Func()) // check if should enter end phase directly
                {
                    _dialogs.SendEndTurn();
                    return new MainPhaseAction(MainPhaseAction.MainAction.ToEndPhase);
                }
                if (exec.Type==ExecutorType.GoToBattlePhase && main.CanBattlePhase && exec.Func()) // check if should enter battle phase directly
                {
                    return new MainPhaseAction(MainPhaseAction.MainAction.ToBattlePhase);
                }
                // NOTICE: GoToBattlePhase and GoToEndPhase has no "card" can be accessed to ShouldExecute(), so instead use exec.Func() to check ...
                // enter end phase and enter battle pahse is in higher priority.

                for (int i = 0; i < main.ActivableCards.Count; ++i)
                {
                    ClientCard card = main.ActivableCards[i];
                    if (ShouldExecute(exec, card, ExecutorType.Activate, main.ActivableDescs[i]))
                    {
                        _dialogs.SendActivate(card.Name);
                        return new MainPhaseAction(MainPhaseAction.MainAction.Activate, card.ActionActivateIndex[main.ActivableDescs[i]]);
                    }
                }
                foreach (ClientCard card in main.MonsterSetableCards)
                {
                    if (ShouldExecute(exec, card, ExecutorType.MonsterSet))
                    {
                        _dialogs.SendSetMonster();
                        return new MainPhaseAction(MainPhaseAction.MainAction.SetMonster, card.ActionIndex);
                    }
                }
                foreach (ClientCard card in main.ReposableCards)
                {
                    if (ShouldExecute(exec, card, ExecutorType.Repos))
                        return new MainPhaseAction(MainPhaseAction.MainAction.Repos, card.ActionIndex);
                }
                foreach (ClientCard card in main.SpecialSummonableCards)
                {
                    if (ShouldExecute(exec, card, ExecutorType.SpSummon))
                    {
                        _dialogs.SendSummon(card.Name);
                        return new MainPhaseAction(MainPhaseAction.MainAction.SpSummon, card.ActionIndex);
                    }
                }
                foreach (ClientCard card in main.SummonableCards)
                {
                    if (ShouldExecute(exec, card, ExecutorType.Summon))
                    {
                        _dialogs.SendSummon(card.Name);
                        return new MainPhaseAction(MainPhaseAction.MainAction.Summon, card.ActionIndex);
                    }
                    if (ShouldExecute(exec, card, ExecutorType.SummonOrSet))
                    {
                        if (main.MonsterSetableCards.Contains(card) && Executor.OnSelectMonsterSummonOrSet(card))
                        {
                            _dialogs.SendSetMonster();
                            return new MainPhaseAction(MainPhaseAction.MainAction.SetMonster, card.ActionIndex);
                        }
                        _dialogs.SendSummon(card.Name);
                        return new MainPhaseAction(MainPhaseAction.MainAction.Summon, card.ActionIndex);
                    }
                }
                foreach (ClientCard card in main.SpellSetableCards)
                {
                    if (ShouldExecute(exec, card, ExecutorType.SpellSet))
                        return new MainPhaseAction(MainPhaseAction.MainAction.SetSpell, card.ActionIndex);
                }
            }

            if (main.CanBattlePhase && Duel.Fields[0].HasAttackingMonster())
                return new MainPhaseAction(MainPhaseAction.MainAction.ToBattlePhase);

            _dialogs.SendEndTurn();
            return new MainPhaseAction(MainPhaseAction.MainAction.ToEndPhase);
        }

        /// <summary>
        /// Called when the AI has to select an option.
        /// </summary>
        /// <param name="options">List of available options.</param>
        /// <returns>Index of the selected option.</returns>
        public int OnSelectOption(IList<long> options)
        {
            int result = Executor.OnSelectOption(options);
            if (result != -1)
                return result;

            if (m_option != -1 && m_option < options.Count)
                return m_option;

            return 0; // Always select the first option.
        }

        public int OnSelectPlace(long cardId, int player, CardLocation location, int available)
        {
            int selector_selected = m_place;
            m_place = 0;

            int executor_selected = Executor.OnSelectPlace(cardId, player, location, available);

            if ((executor_selected & available) > 0)
                return executor_selected & available;
            if ((selector_selected & available) > 0)
                return selector_selected & available;

            // TODO: LinkedZones

            return 0;
        }

        /// <summary>
        /// Called when the AI has to select a card position.
        /// </summary>
        /// <param name="cardId">Id of the card to position on the field.</param>
        /// <param name="positions">List of available positions.</param>
        /// <returns>Selected position.</returns>
        public CardPosition OnSelectPosition(int cardId, IList<CardPosition> positions)
        {
            CardPosition selector_selected = GetSelectedPosition();

            CardPosition executor_selected = Executor.OnSelectPosition(cardId, positions);

            // Selects the selected position if available, the first available otherwise.
            if (positions.Contains(executor_selected))
                return executor_selected;
            if (positions.Contains(selector_selected))
                return selector_selected;

            return positions[0];
        }

        /// <summary>
        /// Called when the AI has to tribute for a synchro monster or ritual monster.
        /// </summary>
        /// <param name="cards">Available cards.</param>
        /// <param name="sum">Result of the operation.</param>
        /// <param name="min">Minimum cards.</param>
        /// <param name="max">Maximum cards.</param>
        /// <param name="mode">True for exact equal.</param>
        /// <returns></returns>
        public IList<ClientCard> OnSelectSum(IList<ClientCard> cards, int sum, int min, int max, long hint, bool mode)
        {
            IList<ClientCard> selected = Executor.OnSelectSum(cards, sum, min, max, hint, mode);
            if (selected != null)
            {
                return selected;
            }

            if (hint == HintMsg.Release || hint == HintMsg.SynchroMaterial)
            {
                if (m_materialSelector != null)
                {
                    selected = m_materialSelector.Select(cards, min, max);
                }
                else
                {
                    switch (hint)
                    {
                        case HintMsg.SynchroMaterial:
                            selected = Executor.OnSelectSynchroMaterial(cards, sum, min, max);
                            break;
                        case HintMsg.Release:
                            selected = Executor.OnSelectRitualTribute(cards, sum, min, max);
                            break;
                    }
                }
                if (selected != null)
                {
                    int s1 = 0, s2 = 0;
                    foreach (ClientCard card in selected)
                    {
                        s1 += card.OpParam1;
                        s2 += (card.OpParam2 != 0) ? card.OpParam2 : card.OpParam1;
                    }
                    if ((mode && (s1 == sum || s2 == sum)) || (!mode && (s1 >= sum || s2 >= sum)))
                    {
                        return selected;
                    }
                }
            }

            if (mode)
            {
                // equal

                if (sum == 0 && min == 0)
                {
                    return new List<ClientCard>();
                }

                if (min <= 1)
                {
                    // try special level first
                    foreach (ClientCard card in cards)
                    {
                        if (card.OpParam2 == sum)
                        {
                            return new[] { card };
                        }
                    }
                    // try level equal
                    foreach (ClientCard card in cards)
                    {
                        if (card.OpParam1 == sum)
                        {
                            return new[] { card };
                        }
                    }
                }

                // try all
                int s1 = 0, s2 = 0;
                foreach (ClientCard card in cards)
                {
                    s1 += card.OpParam1;
                    s2 += (card.OpParam2 != 0) ? card.OpParam2 : card.OpParam1;
                }
                if (s1 == sum || s2 == sum)
                {
                    return cards;
                }

                // try all combinations
                int i = (min <= 1) ? 2 : min;
                while (i <= max && i <= cards.Count)
                {
                    IEnumerable<IEnumerable<ClientCard>> combos = CardContainer.GetCombinations(cards, i);

                    foreach (IEnumerable<ClientCard> combo in combos)
                    {
                        Log(LogLevel.Debug, "--");
                        s1 = 0;
                        s2 = 0;
                        foreach (ClientCard card in combo)
                        {
                            s1 += card.OpParam1;
                            s2 += (card.OpParam2 != 0) ? card.OpParam2 : card.OpParam1;
                        }
                        if (s1 == sum || s2 == sum)
                        {
                            return combo.ToList();
                        }
                    }
                    i++;
                }
            }
            else
            {
                // larger
                if (min <= 1)
                {
                    // try special level first
                    foreach (ClientCard card in cards)
                    {
                        if (card.OpParam2 >= sum)
                        {
                            return new[] { card };
                        }
                    }
                    // try level equal
                    foreach (ClientCard card in cards)
                    {
                        if (card.OpParam1 >= sum)
                        {
                            return new[] { card };
                        }
                    }
                }

                // try all combinations
                int i = (min <= 1) ? 2 : min;
                while (i <= max && i <= cards.Count)
                {
                    IEnumerable<IEnumerable<ClientCard>> combos = CardContainer.GetCombinations(cards, i);

                    foreach (IEnumerable<ClientCard> combo in combos)
                    {
                        Log(LogLevel.Debug, "----");
                        int s1 = 0, s2 = 0;
                        foreach (ClientCard card in combo)
                        {
                            s1 += card.OpParam1;
                            s2 += (card.OpParam2 != 0) ? card.OpParam2 : card.OpParam1;
                        }
                        if (s1 >= sum || s2 >= sum)
                        {
                            return combo.ToList();
                        }
                    }
                    i++;
                }
            }

            Log(LogLevel.Error, "Fail to select sum.");
            return new List<ClientCard>();
        }

        /// <summary>
        /// Called when the AI has to tribute one or more cards.
        /// </summary>
        /// <param name="cards">List of available cards.</param>
        /// <param name="min">Minimal quantity.</param>
        /// <param name="max">Maximal quantity.</param>
        /// <param name="hint">The hint message of the select.</param>
        /// <param name="cancelable">True if you can return an empty list.</param>
        /// <returns>A new list containing the tributed cards.</returns>
        public IList<ClientCard> OnSelectTribute(IList<ClientCard> cards, int min, int max, long hint, bool cancelable)
        {
            IList<ClientCard> selected = Executor.OnSelectCard(cards, min, max, hint, cancelable);
            if (selected != null)
            {
                return selected;
            }

            // Always choose the minimum and lowest atk.
            List<ClientCard> sorted = new List<ClientCard>();
            sorted.AddRange(cards);
            sorted.Sort(CardContainer.CompareCardAttack);

            selected = new List<ClientCard>();

            for (int i = 0; i < min && i < sorted.Count; ++i)
                selected.Add(sorted[i]);

            return selected;
        }

        /// <summary>
        /// Called when the AI has to select yes or no.
        /// </summary>
        /// <param name="desc">Id of the question.</param>
        /// <returns>True for yes, false for no.</returns>
        public bool OnSelectYesNo(long desc)
        {
            if (m_yesno != -1)
                return m_yesno > 0;
            return Executor.OnSelectYesNo(desc);
        }

        /// <summary>
        /// Called when the AI has to select if to continue attacking when replay.
        /// </summary>
        /// <returns>True for yes, false for no.</returns>
        public bool OnSelectBattleReplay()
        {
            return Executor.OnSelectBattleReplay();
        }

        /// <summary>
        /// Called when the AI has to declare a card.
        /// </summary>
        /// <param name="avail">Available card's ids.</param>
        /// <returns>Id of the selected card.</returns>
        public int OnAnnounceCard(IList<int> avail)
        {
            int selected = Executor.OnAnnounceCard(avail);
            if (avail.Contains(selected))
                return selected;
            if (avail.Contains(m_announce))
                return m_announce;
            else if (m_announce > 0)
                Log(LogLevel.Error, "Pre-announced card cant be used: " + m_announce);
            return avail[0];
        }

        // _ Others functions _
        // Those functions are used by the AI behavior.


        private CardSelector m_materialSelector;
        private int m_materialSelectorHint;
        private int m_place;
        private int m_option;
        private int m_number;
        private int m_announce;
        private int m_yesno;
        private IList<CardAttribute> m_attributes = new List<CardAttribute>();
        private IList<CardSelector> m_selector = new List<CardSelector>();
        private IList<CardPosition> m_position = new List<CardPosition>();
        private int m_selector_pointer = -1;
        private IList<CardRace> m_races = new List<CardRace>();

        public void SelectCard(ClientCard card)
        {
            m_selector_pointer = m_selector.Count();
            m_selector.Add(new CardSelector(card));
        }

        public void SelectCard(IList<ClientCard> cards)
        {
            m_selector_pointer = m_selector.Count();
            m_selector.Add(new CardSelector(cards));
        }

        public void SelectCard(int cardId)
        {
            m_selector_pointer = m_selector.Count();
            m_selector.Add(new CardSelector(cardId));
        }

        public void SelectCard(IList<int> ids)
        {
            m_selector_pointer = m_selector.Count();
            m_selector.Add(new CardSelector(ids));
        }

        public void SelectCard(params int[] ids)
        {
            m_selector_pointer = m_selector.Count();
            m_selector.Add(new CardSelector(ids));
        }

        public void SelectCard(CardLocation loc)
        {
            m_selector_pointer = m_selector.Count();
            m_selector.Add(new CardSelector(loc));
        }

        public void SelectNextCard(ClientCard card)
        {
            if (m_selector_pointer == -1)
            {
                Log(LogLevel.Error, "Error: Call SelectNextCard() before SelectCard()");
                m_selector_pointer = 0;
            }
            m_selector.Insert(m_selector_pointer, new CardSelector(card));
        }

        public void SelectNextCard(IList<ClientCard> cards)
        {
            if (m_selector_pointer == -1)
            {
                Log(LogLevel.Error, "Error: Call SelectNextCard() before SelectCard()");
                m_selector_pointer = 0;
            }
            m_selector.Insert(m_selector_pointer, new CardSelector(cards));
        }

        public void SelectNextCard(int cardId)
        {
            if (m_selector_pointer == -1)
            {
                Log(LogLevel.Error, "Error: Call SelectNextCard() before SelectCard()");
                m_selector_pointer = 0;
            }
            m_selector.Insert(m_selector_pointer, new CardSelector(cardId));
        }

        public void SelectNextCard(IList<int> ids)
        {
            if (m_selector_pointer == -1)
            {
                Log(LogLevel.Error, "Error: Call SelectNextCard() before SelectCard()");
                m_selector_pointer = 0;
            }
            m_selector.Insert(m_selector_pointer, new CardSelector(ids));
        }

        public void SelectNextCard(params int[] ids)
        {
            if (m_selector_pointer == -1)
            {
                Log(LogLevel.Error, "Error: Call SelectNextCard() before SelectCard()");
                m_selector_pointer = 0;
            }
            m_selector.Insert(m_selector_pointer, new CardSelector(ids));
        }

        public void SelectNextCard(CardLocation loc)
        {
            if (m_selector_pointer == -1)
            {
                Log(LogLevel.Error, "Error: Call SelectNextCard() before SelectCard()");
                m_selector_pointer = 0;
            }
            m_selector.Insert(m_selector_pointer, new CardSelector(loc));
        }

        public void SelectThirdCard(ClientCard card)
        {
            if (m_selector_pointer == -1)
            {
                Log(LogLevel.Error, "Error: Call SelectThirdCard() before SelectCard()");
                m_selector_pointer = 0;
            }
            m_selector.Insert(m_selector_pointer, new CardSelector(card));
        }

        public void SelectThirdCard(IList<ClientCard> cards)
        {
            if (m_selector_pointer == -1)
            {
                Log(LogLevel.Error, "Error: Call SelectThirdCard() before SelectCard()");
                m_selector_pointer = 0;
            }
            m_selector.Insert(m_selector_pointer, new CardSelector(cards));
        }

        public void SelectThirdCard(int cardId)
        {
            if (m_selector_pointer == -1)
            {
                Log(LogLevel.Error, "Error: Call SelectThirdCard() before SelectCard()");
                m_selector_pointer = 0;
            }
            m_selector.Insert(m_selector_pointer, new CardSelector(cardId));
        }

        public void SelectThirdCard(IList<int> ids)
        {
            if (m_selector_pointer == -1)
            {
                Log(LogLevel.Error, "Error: Call SelectThirdCard() before SelectCard()");
                m_selector_pointer = 0;
            }
            m_selector.Insert(m_selector_pointer, new CardSelector(ids));
        }

        public void SelectThirdCard(params int[] ids)
        {
            if (m_selector_pointer == -1)
            {
                Log(LogLevel.Error, "Error: Call SelectThirdCard() before SelectCard()");
                m_selector_pointer = 0;
            }
            m_selector.Insert(m_selector_pointer, new CardSelector(ids));
        }

        public void SelectThirdCard(CardLocation loc)
        {
            if (m_selector_pointer == -1)
            {
                Log(LogLevel.Error, "Error: Call SelectThirdCard() before SelectCard()");
                m_selector_pointer = 0;
            }
            m_selector.Insert(m_selector_pointer, new CardSelector(loc));
        }

        public void SelectMaterials(ClientCard card, int hint = 0)
        {
            m_materialSelector = new CardSelector(card);
            m_materialSelectorHint = hint;
        }

        public void SelectMaterials(IList<ClientCard> cards, int hint = 0)
        {
            m_materialSelector = new CardSelector(cards);
            m_materialSelectorHint = hint;
        }

        public void SelectMaterials(int cardId, int hint = 0)
        {
            m_materialSelector = new CardSelector(cardId);
            m_materialSelectorHint = hint;
        }

        public void SelectMaterials(IList<int> ids, int hint = 0)
        {
            m_materialSelector = new CardSelector(ids);
            m_materialSelectorHint = hint;
        }

        public void SelectMaterials(CardLocation loc, int hint = 0)
        {
            m_materialSelector = new CardSelector(loc);
            m_materialSelectorHint = hint;
        }

        public void CleanSelectMaterials()
        {
            m_materialSelector = null;
            m_materialSelectorHint = 0;
        }

        public bool HaveSelectedCards()
        {
            return m_selector.Count > 0 || m_materialSelector != null;
        }

        public CardSelector GetSelectedCards()
        {
            CardSelector selected = null;
            if (m_selector.Count > 0)
            {
                selected = m_selector[m_selector.Count - 1];
                m_selector.RemoveAt(m_selector.Count - 1);
            }
            return selected;
        }

        public CardPosition GetSelectedPosition()
        {
            CardPosition selected = CardPosition.FaceUpAttack;
            if (m_position.Count > 0)
            {
                selected = m_position[0];
                m_position.RemoveAt(0);
            }
            return selected;
        }

        public void SelectPosition(CardPosition pos)
        {
            m_position.Add(pos);
        }

        public void SelectPlace(int zones)
        {
            m_place = zones;
        }

        public void SelectOption(int opt)
        {
            m_option = opt;
        }

        public void SelectNumber(int number)
        {
            m_number = number;
        }

        public void SelectAttribute(CardAttribute attribute)
        {
            m_attributes.Clear();
            m_attributes.Add(attribute);
        }

        public void SelectAttributes(CardAttribute[] attributes)
        {
            m_attributes.Clear();
            foreach (CardAttribute attribute in attributes)
                m_attributes.Add(attribute);
        }

        public void SelectRace(CardRace race)
        {
            m_races.Clear();
            m_races.Add(race);
        }

        public void SelectRaces(CardRace[] races)
        {
            m_races.Clear();
            foreach (CardRace race in races)
                m_races.Add(race);
        }

        public void SelectAnnounceID(int id)
        {
            m_announce = id;
        }

        public void SelectYesNo(bool opt)
        {
            m_yesno = opt ? 1 : 0;
        }

        /// <summary>
        /// Called when the AI has to declare a number.
        /// </summary>
        /// <param name="numbers">List of available numbers.</param>
        /// <returns>Index of the selected number.</returns>
        public int OnAnnounceNumber(IList<int> numbers)
        {
            if (numbers.Contains(m_number))
                return numbers.IndexOf(m_number);

            return Executor.Rand.Next(0, numbers.Count); // Returns a random number.
        }

        /// <summary>
        /// Called when the AI has to declare one or more attributes.
        /// </summary>
        /// <param name="count">Quantity of attributes to declare.</param>
        /// <param name="attributes">List of available attributes.</param>
        /// <returns>A list of the selected attributes.</returns>
        public virtual IList<CardAttribute> OnAnnounceAttrib(int count, IList<CardAttribute> attributes)
        {
            IList<CardAttribute> foundAttributes = m_attributes.Where(attributes.Contains).ToList();
            if (foundAttributes.Count > 0)
                return foundAttributes;

            return attributes; // Returns the first available Attribute.
        }

        /// <summary>
        /// Called when the AI has to declare one or more races.
        /// </summary>
        /// <param name="count">Quantity of races to declare.</param>
        /// <param name="races">List of available races.</param>
        /// <returns>A list of the selected races.</returns>
        public virtual IList<CardRace> OnAnnounceRace(int count, IList<CardRace> races)
        {
            if(CampaignPilot != null && CampaignPilot.InsectRace && count==1 && races.Contains(CardRace.Insect)) return new List<CardRace>{CardRace.Insect};
            IList<CardRace> foundRaces = m_races.Where(races.Contains).ToList();
            if (foundRaces.Count > 0)
                return foundRaces;

            return races; // Returns the first available Races.
        }

        public BattlePhaseAction Attack(ClientCard attacker, ClientCard defender)
        {
            Executor.SetCard(0, attacker, -1);
            if (defender != null)
            {
                string cardName = defender.Name ?? "monster";
                attacker.ShouldDirectAttack = false;
                _dialogs.SendAttack(attacker.Name, cardName);
                SelectCard(defender);
            }
            else
            {
                attacker.ShouldDirectAttack = true;
                _dialogs.SendDirectAttack(attacker.Name);
            }
            return new BattlePhaseAction(BattlePhaseAction.BattleAction.Attack, attacker.ActionIndex);
        }

        public BattlePhaseAction ToEndPhase()
        {
            _dialogs.SendEndTurn();
            return new BattlePhaseAction(BattlePhaseAction.BattleAction.ToEndPhase);
        }
        public BattlePhaseAction ToMainPhase2()
        {
            return new BattlePhaseAction(BattlePhaseAction.BattleAction.ToMainPhaseTwo);
        }

        [System.Runtime.Serialization.DataContract]
        private sealed class OllamaRequest
        {
            [System.Runtime.Serialization.DataMember] public string model = "qwen2.5:7b";
            [System.Runtime.Serialization.DataMember] public string prompt;
            [System.Runtime.Serialization.DataMember] public bool stream = false;
            [System.Runtime.Serialization.DataMember] public string keep_alive = "30m";
            [System.Runtime.Serialization.DataMember] public OllamaOptions options = new OllamaOptions();
        }
        [System.Runtime.Serialization.DataContract]
        private sealed class OllamaOptions
        {
            [System.Runtime.Serialization.DataMember] public int num_predict = 12;
            [System.Runtime.Serialization.DataMember] public double temperature = 0.1;
        }
        [System.Runtime.Serialization.DataContract]
        private sealed class OllamaResponse
        {
            [System.Runtime.Serialization.DataMember] public string response;
        }
        private string OllamaCard(ClientCard c)
        {
            if (c == null) return "none";
            return (c.Name ?? "unknown") + " | ATK " + c.Attack + " | " +
                (c.Data == null ? "" : c.Data.Description);
        }
        private bool OllamaHoldAsh()
        {
            try
            {
                var chain = Duel.CurrentChain.LastOrDefault();
                if (chain == null || chain.Id == 0) return false;
                var enemy = Duel.Fields[1];
                var bot = Duel.Fields[0];
                var prompt = "You are a Yu-Gi-Oh TCG strategy assistant. Ash Blossom is legally available as an optional response. " +
                    "Choose whether to save it for a more important effect or allow the existing bot strategy to use it. " +
                    "Reply only HOLD or ALLOW. Do not invent hidden cards. When uncertain choose ALLOW. " +
                    "Turn: " + Duel.Turn + "; phase: " + Duel.Phase + "; opponent hand size: " + enemy.Hand.Count +
                    "; LP bot/opponent: " + bot.LifePoints + "/" + enemy.LifePoints +
                    "; opponent activated card: " + OllamaCard(chain) +
                    "; opponent visible monsters: " + string.Join("; ", enemy.MonsterZone.Where(c => c != null && c.IsFaceup()).Select(OllamaCard)) +
                    "; own hand: " + string.Join("; ", bot.Hand.Select(OllamaCard));
                var request = (System.Net.HttpWebRequest)System.Net.WebRequest.Create("http://127.0.0.1:11434/api/generate");
                request.Method = "POST";
                request.Proxy = null;
                request.ContentType = "application/json";
                request.Timeout = 30000;
                request.ReadWriteTimeout = 30000;
                var serializer = new System.Runtime.Serialization.Json.DataContractJsonSerializer(typeof(OllamaRequest));
                byte[] payload;
                using (var buffer = new System.IO.MemoryStream())
                {
                    serializer.WriteObject(buffer, new OllamaRequest { prompt = prompt });
                    payload = buffer.ToArray();
                }
                request.ContentLength = payload.Length;
                using (var stream = request.GetRequestStream()) stream.Write(payload, 0, payload.Length);
                using (var response = request.GetResponse())
                using (var stream = response.GetResponseStream())
                {
                    var result = (OllamaResponse)new System.Runtime.Serialization.Json.DataContractJsonSerializer(typeof(OllamaResponse)).ReadObject(stream);
                    var decision = (result.response ?? "").Trim().ToUpperInvariant();
                    Log(LogLevel.Info, "[Ollama] Ash Blossom: " + decision);
                    return decision == "HOLD";
                }
            }
            catch (System.Exception ex)
            {
                Log(LogLevel.Info, "[Ollama] fallback: " + ex.Message);
                return false;
            }
        }

        private bool ToonMode { get { return Executor != null && Executor.Deck == "AI_ToonLucky"; } }
        private const int Rabbit = 45536531, Cat = 72921536, Box = 8915275, Soldier = 28711704,
            Blue = 53183600, Magician = 21296502, Red = 31733941, Harpie = 64116319,
            Perfect = 7293697, Kingdom = 43175858, Bookmark = 91500017, Table = 89997728,
            Flip = 27699122, Terror = 53094821, Ultimate = 71808988, BigEye = 80117527, Flare = 44405066;
        private bool ToonWorld()
        {
            return Duel.Fields[0].SpellZone.Any(c => c != null && c.IsFaceup() && (c.Id == Perfect || c.Id == Kingdom));
        }
        private bool ToonHave(int id)
        {
            var b = Duel.Fields[0];
            return b.Hand.Concat(b.MonsterZone).Concat(b.SpellZone).Any(c => c != null && c.Id == id);
        }
        private string ToonCard(ClientCard c, bool offered = false)
        {
            if (c == null) return "none";
            if (c.Id == 0 || (c.Controller == 1 && (c.Location == CardLocation.Hand || c.Location == CardLocation.Deck || c.Location == CardLocation.Extra || c.IsFacedown())))
                return "unknown opponent card (" + c.Location + ")";
            string desc = c.Data == null ? "" : c.Data.Description ?? "";
            return (c.Name ?? c.Id.ToString()) + " [" + c.Location + ", ATK " + c.Attack + "]" + (offered ? ": " + desc : "");
        }
        private string ToonState()
        {
            var b = Duel.Fields[0]; var e = Duel.Fields[1];
            return "Turn " + Duel.Turn + " phase " + Duel.Phase + " player " + Duel.Player + " (0=self); LP " + b.LifePoints + "/" + e.LifePoints +
                "; own deck size " + b.Deck.Count + "; own hand: " + string.Join("; ", b.Hand.Select(c => ToonCard(c))) +
                "; own field: " + string.Join("; ", b.MonsterZone.Concat(b.SpellZone).Where(c => c != null).Select(c => ToonCard(c))) +
                "; opponent field: " + string.Join("; ", e.MonsterZone.Concat(e.SpellZone).Where(c => c != null).Select(c => ToonCard(c))) +
                "; own grave: " + string.Join("; ", b.Graveyard.Select(c => ToonCard(c))) +
                "; last chain: " + (Duel.LastChainPlayer == -1 ? "none" : Duel.LastChainPlayer.ToString()) + " " + ToonCard(Duel.CurrentChain.LastOrDefault(), true);
        }
        private void ToonLog(string message)
        {
            try { Log(LogLevel.Info, "[Toon-Ollama] " + message); } catch { }
            try {
                string folder = System.IO.Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.LocalApplicationData), "WindBot-Toon");
                System.IO.Directory.CreateDirectory(folder);
                System.IO.File.AppendAllText(System.IO.Path.Combine(folder, "decisions.log"), System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " " + message.Replace("\r", " ").Replace("\n", " ") + System.Environment.NewLine);
            } catch { }
        }
        // All options come from the duel engine. Qwen may return only one listed index.
        public int ToonChoose(string purpose, IList<string> options, int fallback)
        {
            if (options.Count == 0) return -1;
            if (options.Count == 1) { ToonLog("RULE " + purpose + " | " + options[0]); return 0; }
            string prompt = "You are Pegasus, a Yu-Gi-Oh Toon deck pilot. Reply ONLY with one integer index listed below. Never invent actions. " +
                "Priorities: lethal direct attack when allowed; establish Perfect Toon World; use Funny Dark Rabbit and its extra normal summon; search missing starters, Comic Cat, Evil Box; save Comic Cat to tribute enemy monsters when possible; set Toon Terror; protect World and avoid running out of deck. " +
                "Toon monsters often cannot attack on the summon turn; BLS can but cannot attack after its banish effect. Ultimate Dragon enables direct attacks; do not sacrifice ready lethal damage for unnecessary Xyz. " +
                "Options ordered by heuristic preference, choose 0 if uncertain. " + ToonState() + "\nTask: " + purpose + "\n" +
                string.Join("\n", options.Select((s, i) => i + ": " + s));
            try {
                var request = (System.Net.HttpWebRequest)System.Net.WebRequest.Create("http://127.0.0.1:11434/api/generate");
                request.Method = "POST"; request.Proxy = null; request.ContentType = "application/json";
                request.Timeout = 30000; request.ReadWriteTimeout = 30000;
                var serializer = new System.Runtime.Serialization.Json.DataContractJsonSerializer(typeof(OllamaRequest));
                byte[] bytes;
                using (var b = new System.IO.MemoryStream()) {
                    serializer.WriteObject(b, new OllamaRequest { prompt = prompt, options = new OllamaOptions { num_predict = 5, temperature = 0.1 } }); bytes = b.ToArray();
                }
                request.ContentLength = bytes.Length;
                using (var s = request.GetRequestStream()) s.Write(bytes, 0, bytes.Length);
                using (var response = request.GetResponse())
                using (var s = response.GetResponseStream()) {
                    var output = (OllamaResponse)new System.Runtime.Serialization.Json.DataContractJsonSerializer(typeof(OllamaResponse)).ReadObject(s);
                    int chosen;
                    if (int.TryParse((output.response ?? "").Trim(), out chosen) && chosen >= 0 && chosen < options.Count) {
                        ToonLog("AI " + purpose + " | " + chosen + " | " + options[chosen]); return chosen;
                    }
                    ToonLog("FALLBACK invalid answer: " + (output.response ?? ""));
                }
            } catch (System.Exception ex) { ToonLog("FALLBACK " + ex.Message); }
            ToonLog("RULE " + purpose + " | " + options[fallback]); return fallback;
        }
        private sealed class ToonAction
        {
            public MainPhaseAction Action;
            public ClientCard Card;
            public int Score;
            public string Text;
        }
        private int ToonActivationScore(ClientCard c, long desc, bool chain)
        {
            if (c == null || c.Id == 0 || c.IsDisabled() || (_activatedCards.ContainsKey(c.Id) && _activatedCards[c.Id] >= 9)) return -1;
            bool world = ToonWorld(); bool enemy = Duel.Fields[1].GetMonsterCount() > 0;
            bool ownTurn = Duel.Player == 0;
            switch(c.Id) {
                case Perfect:
                    if (c.Location == CardLocation.Hand || c.IsFacedown()) return world ? -1 : 100;
                    if (chain) return Duel.LastChainPlayer == 1 ? 35 : -1;
                    return Duel.Fields[0].Deck.Count > 1 ? 92 : -1;
                case Kingdom: return world || Duel.Fields[0].Deck.Count < 5 ? -1 : 78;
                case Table: case Bookmark: return Duel.Fields[0].Deck.Count > 1 ? 95 : -1;
                case Rabbit: return !world ? 110 : 68;
                case Flip: return world && Duel.Fields[0].Deck.Count > 3 ? 76 : -1;
                case Cat: return enemy && world ? (ownTurn ? 73 : 93) : -1;
                case Box: return c.Location == CardLocation.Hand ? 89 : (Duel.LastChainPlayer == 1 ? 50 : -1);
                case Magician: return ownTurn ? 80 : -1;
                case Red: return ownTurn ? 83 : -1;
                case Harpie: return c.Location == CardLocation.Hand ? 69 : 88;
                case Terror: return Duel.LastChainPlayer == 1 ? 98 : -1;
                case Soldier: return ownTurn && (enemy || Duel.Fields[1].GetSpellCount() > 0) ? 45 : -1;
                case Ultimate: return chain ? 80 : 83;
                case BigEye: return enemy ? 75 : -1;
                case Flare: return ownTurn ? 45 : -1;
                default: return -1;
            }
        }
        private void ToonCountActivation(ClientCard c)
        {
            if (c == null || c.Id == 0) return;
            int n; _activatedCards.TryGetValue(c.Id, out n); _activatedCards[c.Id] = n + 1;
        }
        private MainPhaseAction ToonMain(MainPhase main)
        {
            var list = new List<ToonAction>();
            for (int i = 0; i < main.ActivableCards.Count; i++) {
                var c = main.ActivableCards[i]; var d = main.ActivableDescs[i]; int score = ToonActivationScore(c, d, false);
                if (score >= 0) list.Add(new ToonAction { Card=c, Score=score, Text="activate " + ToonCard(c,true) + " effect-id " + d,
                    Action=new MainPhaseAction(MainPhaseAction.MainAction.Activate,c.ActionActivateIndex[d]) });
            }
            foreach (var c in main.SummonableCards) {
                int score = c.Id == Rabbit ? 104 : c.Id == Cat ? 85 : c.Id == Harpie ? 55 : -1;
                if (score >= 0) list.Add(new ToonAction { Card=c, Score=score, Text="normal summon " + ToonCard(c,true), Action=new MainPhaseAction(MainPhaseAction.MainAction.Summon,c.ActionIndex) });
            }
            foreach (var c in main.SpecialSummonableCards) {
                int score = c.Id == Ultimate ? 91 : c.Id == Soldier ? 82 : c.Id == BigEye ? 38 : c.Id == Flare ? 25 : c.Id == Blue ? 50 : 67;
                list.Add(new ToonAction { Card=c, Score=score, Text="special summon " + ToonCard(c,true), Action=new MainPhaseAction(MainPhaseAction.MainAction.SpSummon,c.ActionIndex) });
            }
            foreach (var c in main.SpellSetableCards.Where(c => c.Id == Terror || c.Id == Flip)) {
                if(c.Id == Flip && ToonWorld()) continue;
                list.Add(new ToonAction { Card=c, Score=c.Id == Terror ? 88 : 20, Text="set " + ToonCard(c,true), Action=new MainPhaseAction(MainPhaseAction.MainAction.SetSpell,c.ActionIndex) });
            }
            foreach (var c in main.ReposableCards.Where(c => c.IsFaceup() && c.IsDefense() && c.Attack >= 1500))
                list.Add(new ToonAction { Card=c, Score=45, Text="change to attack " + ToonCard(c), Action=new MainPhaseAction(MainPhaseAction.MainAction.Repos,c.ActionIndex) });
            if (main.CanBattlePhase && Duel.Fields[0].HasAttackingMonster())
                list.Add(new ToonAction { Score=50, Text="enter battle phase", Action=new MainPhaseAction(MainPhaseAction.MainAction.ToBattlePhase) });
            if (main.CanEndPhase) list.Add(new ToonAction { Score=0, Text="end turn", Action=new MainPhaseAction(MainPhaseAction.MainAction.ToEndPhase) });
            if (list.Count == 0) return null;
            // Avoid offering the model a premature pass during obvious setup; always retain a legal pass when nothing else is useful.
            int best = list.Max(a => a.Score);
            var choices = list.Where(a => a.Score >= best - 32).OrderByDescending(a=>a.Score).Take(6).ToList();
            var selected = choices[ToonChoose("main phase",choices.Select(a=>a.Text).ToList(),0)];
            if (selected.Action.Action == MainPhaseAction.MainAction.Activate) ToonCountActivation(selected.Card);
            return selected.Action;
        }
        private int ToonChain(IList<ClientCard> cards, IList<long> descs, bool forced)
        {
            var ids = Enumerable.Range(0,cards.Count).Where(i=>ToonActivationScore(cards[i],descs[i],true)>=0).OrderByDescending(i=>ToonActivationScore(cards[i],descs[i],true)).Take(6).ToList();
            if (ids.Count == 0) return forced ? 0 : -1;
            var options = ids.Select(i=>"activate " + ToonCard(cards[i],true) + " effect-id " + descs[i]).ToList();
            if (!forced) { ids.Add(-1); options.Add("pass / save interruption"); }
            int chosen = ids[ToonChoose("chain response", options, 0)];
            if (chosen >= 0) ToonCountActivation(cards[chosen]);
            return chosen;
        }
        private int ToonTargetScore(ClientCard c, long hint)
        {
            if (c == null) return -1000;
            if (hint == HintMsg.Release || hint == HintMsg.Tribute || hint == HintMsg.Destroy || hint == HintMsg.Remove || hint == HintMsg.Control || hint == HintMsg.ReturnToHand || hint == HintMsg.Disable) {
                if (c.Controller == 1) return 1000 + (c.IsFaceup() ? System.Math.Max(0,c.Attack)/100 : 5);
                if (hint == HintMsg.Release || hint == HintMsg.Tribute) return 20 - System.Math.Max(0,c.Attack)/100;
            }
            if (hint == HintMsg.Discard || hint == HintMsg.ToGrave || hint == HintMsg.FusionMaterial || hint == HintMsg.XyzMaterial || hint == HintMsg.RemoveXyz) {
                if (hint == HintMsg.FusionMaterial && c.Id == Blue) return 120;
                if (c.Location == CardLocation.Grave) return 100;
                if (c.Id == Blue) return 85;
                if (c.Id == Perfect && ToonWorld()) return 80;
                return 30 - System.Math.Max(0,c.Attack)/100;
            }
            if (hint == HintMsg.Set && c.Id == Terror) return 150;
            if (hint == HintMsg.SpSummon) {
                if(c.Id == Ultimate) return 130;
                if(c.Id == Soldier && Duel.Player == 0) return 105;
                if(c.Id == Magician) return 100;
                if(c.Id == Red) return 95;
                if(c.Id == Box) return 88;
                if(c.Id == Rabbit) return 84;
                if(c.Id == Cat) return 80;
                return 50;
            }
            if (!ToonWorld() && !ToonHave(Perfect) && c.Id == Perfect) return 150;
            if (!ToonHave(Rabbit) && c.Id == Rabbit) return 125;
            if (!ToonHave(Cat) && c.Id == Cat) return 115;
            if (!ToonHave(Box) && c.Id == Box) return 108;
            if (!ToonHave(Terror) && c.Id == Terror) return 103;
            if (!ToonHave(Flip) && c.Id == Flip) return 95;
            if (c.Id == Blue) return 70;
            return 45;
        }
        public IList<ClientCard> ToonSelectCards(IList<ClientCard> cards, int min, int max, long hint, bool cancelable)
        {
            if (cards.Count == 0 || max == 0) return new List<ClientCard>();
            if (hint == HintMsg.AttackTarget) return null;
            if (min == 0 && cancelable) return new List<ClientCard>();
            if (min > cards.Count) return null;
            var ranked = cards.OrderByDescending(c=>ToonTargetScore(c,hint)).ToList();
            if (min == 1 && ranked.Count > 1 && hint != HintMsg.FusionMaterial && hint != HintMsg.XyzMaterial && hint != HintMsg.Release && hint != HintMsg.Tribute) {
                var choices = ranked.Take(6).ToList();
                int n = ToonChoose("select card; hint " + hint,choices.Select(c=>ToonCard(c,true)).ToList(),0);
                return new List<ClientCard>{choices[n]};
            }
            // Multi-card material requirements remain in the game engine; do not invent counts.
            return ranked.Take(min).ToList();
        }

        private bool ShouldExecute(CardExecutor exec, ClientCard card, ExecutorType type, long desc = -1)
        {
            if (card.Id != 0 && type == ExecutorType.Activate)
            {
                if (_activatedCards.ContainsKey(card.Id) && _activatedCards[card.Id] >= 9)
                    return false;
                if (!Executor.OnPreActivate(card))
                    return false;
            }
            Executor.SetCard(type, card, desc);
            bool result = card != null && exec.Type == type &&
                (exec.CardId == -1 || exec.CardId == card.Id) &&
                (exec.Func == null || exec.Func());
            if (card.Id != 0 && type == ExecutorType.Activate && result)
            {
                int count = card.IsDisabled() ? 3 : 1;
                if (!_activatedCards.ContainsKey(card.Id))
                {
                    _activatedCards.Add(card.Id, count);
                }
                else
                {
                    _activatedCards[card.Id] += count;
                }
            }
            return result;
        }
    }
}
