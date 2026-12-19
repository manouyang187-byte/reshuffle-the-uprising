using System.Collections.Generic;
using PokerKing.FightingSceneNS.Logic.SlotRules;
using PokerKing.Models;

namespace PokerKing.FightingSceneNS.Logic
{
    /// <summary>
    /// Resolves the three slots at the end of an act.
    /// <see cref="EvaluateWinners"/> records pending rewards without changing balances.
    /// <see cref="ApplyWinnerRewards"/> distributes pots and clears temporary effects.
    /// </summary>
    public class BattleSettler
    {
        public class SettleResult
        {
            public Dictionary<string, Faction?> SlotWinners = new Dictionary<string, Faction?>();
            public Dictionary<string, int> RegulatorPotGain = new Dictionary<string, int>();
            public Dictionary<string, int> LiberatorPotGain = new Dictionary<string, int>();
        }

        public SettleResult EvaluateWinners(BattleModel battle)
        {
            var ret = new SettleResult();
            var ctx = BuildContext(battle);

            ApplyEffects(ctx.Regulator, battle);
            ApplyEffects(ctx.Liberator, battle);

            foreach (var slot in battle.Slots)
            {
                ctx.ExtraPotForRegulator = 0;
                ctx.ExtraPotForLiberator = 0;
                ctx.PotShareForLoser = 0;

                Faction? winner;
                if (slot.IsFixed && (ctx.Regulator?.IgnoresFixedSlot == true || ctx.Liberator?.IgnoresFixedSlot == true))
                {
                    winner = ctx.Regulator?.IgnoresFixedSlot == true ? Faction.Liberator : Faction.Regulator;
                }
                else
                {
                    var rule = SlotRuleRegistry.Get(slot.RuleId);
                    winner = rule?.Resolve(slot, ctx);
                }

                slot.Winner = winner;
                ret.SlotWinners[slot.RuleId] = winner;

                if (winner.HasValue)
                {
                    slot.PendingSettlementExtraPot = winner.Value == Faction.Regulator
                        ? ctx.ExtraPotForRegulator
                        : ctx.ExtraPotForLiberator;
                    slot.PendingPotShareForLoser = ctx.PotShareForLoser;
                }
                else
                {
                    slot.PendingSettlementExtraPot = 0;
                    slot.PendingPotShareForLoser = 0;
                }
            }

            return ret;
        }

        public SettleResult ApplyWinnerRewards(BattleModel battle)
        {
            var ret = new SettleResult();
            var ctx = BuildContext(battle);

            foreach (var slot in battle.Slots)
            {
                var winner = slot.Winner;
                ret.SlotWinners[slot.RuleId] = winner;

                if (!winner.HasValue)
                {
                    slot.Pot = 0;
                    slot.PendingSettlementExtraPot = 0;
                    slot.PendingPotShareForLoser = 0;
                    continue;
                }

                int extraPot = slot.PendingSettlementExtraPot;
                int pot = slot.Pot + extraPot;

                if (winner.Value == Faction.Regulator)
                {
                    ret.RegulatorPotGain[slot.RuleId] = pot;
                    ctx.Regulator.Chips += pot;
                }
                else
                {
                    ret.LiberatorPotGain[slot.RuleId] = pot;
                    ctx.Liberator.Chips += pot;
                }

                int loserShare = slot.PendingPotShareForLoser;
                if (loserShare > 0)
                {
                    var loserFaction = winner.Value == Faction.Regulator ? Faction.Liberator : Faction.Regulator;
                    var loser = battle.GetSide(loserFaction);
                    if (loser != null) loser.Chips += loserShare;
                }

                slot.Pot = 0;
                slot.PendingSettlementExtraPot = 0;
                slot.PendingPotShareForLoser = 0;
            }

            battle.ClearAllPointOverrides();
            ctx.Regulator?.PreSettleEffectsThisAct.Clear();
            ctx.Liberator?.PreSettleEffectsThisAct.Clear();

            return ret;
        }

        /// <summary>Resolve and pay out immediately when no review is needed.</summary>
        public SettleResult Settle(BattleModel battle)
        {
            var r = EvaluateWinners(battle);
            ApplyWinnerRewards(battle);
            return r;
        }

        private static ResolveContext BuildContext(BattleModel battle)
        {
            return new ResolveContext
            {
                Regulator = battle.Self.Faction == Faction.Regulator ? battle.Self : battle.Opponent,
                Liberator = battle.Self.Faction == Faction.Liberator ? battle.Self : battle.Opponent,
                Act = battle.CurrentAct
            };
        }

        private static void ApplyEffects(BattleSideState side, BattleModel battle)
        {
            if (side == null) return;
            foreach (var eff in side.PreSettleEffectsPersistent) eff?.Invoke(battle);
            foreach (var eff in side.PreSettleEffectsThisAct) eff?.Invoke(battle);
        }
    }
}
