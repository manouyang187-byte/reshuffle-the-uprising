using System;
using System.Collections.Generic;
using PokerKing.Models;

namespace PokerKing.FightingSceneNS.Logic.CharacterSkills.Stub
{
    /// <summary>
    /// Shared character skill behavior.
    /// Subclass contract
    ///   Validation must leave state unchanged.
    ///   Check the context before applying any effects.
    /// </summary>
    public abstract class CharacterSkillBase : ICharacterSkill
    {
        public abstract string CharacterId { get; }
        public abstract Faction Faction { get; }
        public abstract BattlePhase TriggerPhase { get; }
        public bool IsOnceOnly => true;
        public virtual int RequiredDiscardCount => 0;
        public virtual bool NeedsTargetSlot => false;

        public virtual bool CanUse(SkillContext ctx)
        {
            if (ctx?.Self == null) return false;
            if (ctx.Self.CharacterSkillUsed) return false;
            if (ctx.Phase != TriggerPhase) return false;
            return true;
        }

        public virtual bool ValidateContext(SkillContext ctx)
        {
            if (ctx == null) return false;
            // Check the required count and verify that the hand contains every selected card.
            int needed = RequiredDiscardCount;
            if (needed > 0)
            {
                if (ctx.SelectedCards == null || ctx.SelectedCards.Count != needed) return false;
                foreach (var c in ctx.SelectedCards)
                    if (c == null || !ctx.Self.Hand.Contains(c)) return false;
            }
            if (NeedsTargetSlot && ctx.TargetSlot == null) return false;
            return true;
        }

        public abstract bool Execute(SkillContext ctx);

        // ---------- helpers ----------
        protected static void DiscardAll(List<CardModel> hand, List<CardModel> targets)
        {
            foreach (var c in targets) hand.Remove(c);
        }
    }

    // Regulators (X)

    /// <summary>General: spend a spade to reduce opposing odd ranks by two, down to zero.</summary>
    public class GeneralSkill : CharacterSkillBase
    {
        public override string CharacterId => "X_General";
        public override Faction Faction => Faction.Regulator;
        public override BattlePhase TriggerPhase => BattlePhase.Lure;
        public override int RequiredDiscardCount => 1;

        public override bool ValidateContext(SkillContext ctx)
        {
            if (!base.ValidateContext(ctx)) return false;
            return ctx.SelectedCards[0].Suit == CardSuit.Spade;
        }

        public override bool Execute(SkillContext ctx)
        {
            if (!ValidateContext(ctx)) return false;
            DiscardAll(ctx.Self.Hand, ctx.SelectedCards);
            ctx.Self.CharacterSkillUsed = true;

            ctx.Self.PreSettleEffectsThisAct.Add(battle =>
            {
                foreach (var slot in battle.Slots)
                    foreach (var c in slot.GetCards(Faction.Liberator))
                        if (c.IsOdd) c.PointOverride = Math.Max(0, c.EffectivePoint - 2);
            });
            return true;
        }
    }

    /// <summary>Banker: spend a diamond to select the starting rank for the run.</summary>
    public class BankerSkill : CharacterSkillBase
    {
        public override string CharacterId => "X_Banker";
        public override Faction Faction => Faction.Regulator;
        public override BattlePhase TriggerPhase => BattlePhase.Deploy;
        public override int RequiredDiscardCount => 1;

        public override bool ValidateContext(SkillContext ctx)
        {
            if (!base.ValidateContext(ctx)) return false;
            return ctx.SelectedCards[0].Suit == CardSuit.Diamond;
        }

        public override bool Execute(SkillContext ctx)
        {
            if (!ValidateContext(ctx)) return false;
            int target = ctx.SelectedCards[0].RawPoint;
            DiscardAll(ctx.Self.Hand, ctx.SelectedCards);
            ctx.Self.CharacterSkillUsed = true;

            ctx.Self.PreSettleEffectsThisAct.Add(battle =>
            {
                int t = target;
                while (t > 0)
                {
                    bool matched = false;
                    foreach (var slot in battle.Slots)
                        foreach (var c in slot.GetCards(Faction.Liberator))
                            if (c.EffectivePoint == t) { c.PointOverride = 0; matched = true; }
                    if (!matched) break;
                    t -= 1;
                }
            });
            return true;
        }
    }

    /// <summary>Bishop: cards matching the discarded suit take the discarded rank at settlement.</summary>
    public class BishopSkill : CharacterSkillBase
    {
        public override string CharacterId => "X_Bishop";
        public override Faction Faction => Faction.Regulator;
        public override BattlePhase TriggerPhase => BattlePhase.Deploy;
        public override int RequiredDiscardCount => 1;

        public override bool Execute(SkillContext ctx)
        {
            if (!ValidateContext(ctx)) return false;
            var card = ctx.SelectedCards[0];
            var targetSuit = card.Suit;
            int targetPoint = card.RawPoint;
            DiscardAll(ctx.Self.Hand, ctx.SelectedCards);
            ctx.Self.CharacterSkillUsed = true;

            ctx.Self.PreSettleEffectsThisAct.Add(battle =>
            {
                foreach (var slot in battle.Slots)
                {
                    void Apply(List<CardModel> cs)
                    { foreach (var c in cs) if (c.Suit == targetSuit) c.PointOverride = targetPoint; }
                    Apply(slot.RegulatorCards);
                    Apply(slot.LiberatorCards);
                }
            });
            return true;
        }
    }

    /// <summary>Duke: gain a jack of spades and suppress opposing jacks for the match.</summary>
    public class DukeSkill : CharacterSkillBase
    {
        public override string CharacterId => "X_Duke";
        public override Faction Faction => Faction.Regulator;
        public override BattlePhase TriggerPhase => BattlePhase.Lure;
        public override int RequiredDiscardCount => 0;

        public override bool Execute(SkillContext ctx)
        {
            if (!CanUse(ctx)) return false;
            ctx.Self.CharacterSkillUsed = true;
            ctx.Self.IgnoresFixedSlot = true;

            ctx.Self.Hand.Add(new CardModel
            {
                Uid = $"duke-spadej-{Guid.NewGuid():N}",
                Suit = CardSuit.Spade,
                Rank = CardRank.Jack,
                IsRevealed = true
            });

            ctx.Self.PreSettleEffectsPersistent.Add(battle =>
            {
                foreach (var slot in battle.Slots)
                    foreach (var c in slot.GetCards(Faction.Liberator))
                        if (c.Rank == CardRank.Jack) c.PointOverride = 0;
            });
            return true;
        }
    }

    /// <summary>Prince: discard a jack, queen and king to zero the five highest opposing cards.</summary>
    public class PrinceSkill : CharacterSkillBase
    {
        public override string CharacterId => "X_Prince";
        public override Faction Faction => Faction.Regulator;
        public override BattlePhase TriggerPhase => BattlePhase.Deploy;
        public override int RequiredDiscardCount => 3;

        public override bool ValidateContext(SkillContext ctx)
        {
            if (!base.ValidateContext(ctx)) return false;
            bool hasJ = false, hasQ = false, hasK = false;
            foreach (var c in ctx.SelectedCards)
            {
                if (c.Rank == CardRank.Jack)  hasJ = true;
                else if (c.Rank == CardRank.Queen) hasQ = true;
                else if (c.Rank == CardRank.King)  hasK = true;
            }
            return hasJ && hasQ && hasK;
        }

        public override bool Execute(SkillContext ctx)
        {
            if (!ValidateContext(ctx)) return false;
            DiscardAll(ctx.Self.Hand, ctx.SelectedCards);
            ctx.Self.CharacterSkillUsed = true;

            ctx.Self.PreSettleEffectsThisAct.Add(battle =>
            {
                var all = new List<CardModel>();
                foreach (var slot in battle.Slots) all.AddRange(slot.GetCards(Faction.Liberator));
                all.Sort((a, b) => b.EffectivePoint.CompareTo(a.EffectivePoint));
                int n = Math.Min(5, all.Count);
                for (int i = 0; i < n; i++) all[i].PointOverride = 0;
            });
            return true;
        }
    }

    // Liberators (R)

    /// <summary>Peasant: spend a spade face card to copy clubs as diamonds.</summary>
    public class PeasantSkill : CharacterSkillBase
    {
        public override string CharacterId => "R_Peasant";
        public override Faction Faction => Faction.Liberator;
        public override BattlePhase TriggerPhase => BattlePhase.Lure;
        public override int RequiredDiscardCount => 1;

        public override bool ValidateContext(SkillContext ctx)
        {
            if (!base.ValidateContext(ctx)) return false;
            var c = ctx.SelectedCards[0];
            return c.Suit == CardSuit.Spade && c.IsFaceCard;
        }

        public override bool Execute(SkillContext ctx)
        {
            if (!ValidateContext(ctx)) return false;
            DiscardAll(ctx.Self.Hand, ctx.SelectedCards);
            ctx.Self.CharacterSkillUsed = true;

            // Create a matching diamond for each club left in hand.
            var clubs = ctx.Self.Hand.FindAll(c => c.Suit == CardSuit.Club);
            foreach (var club in clubs)
            {
                ctx.Self.Hand.Add(new CardModel
                {
                    Uid = $"peasant-d-{Guid.NewGuid():N}",
                    Suit = CardSuit.Diamond,
                    Rank = club.Rank,
                    IsRevealed = true
                });
            }
            return true;
        }
    }

    /// <summary>Worker: spend two hearts to zero both sides' cards worth seven or less.</summary>
    public class WorkerSkill : CharacterSkillBase
    {
        public override string CharacterId => "R_Worker";
        public override Faction Faction => Faction.Liberator;
        public override BattlePhase TriggerPhase => BattlePhase.Deploy;
        public override int RequiredDiscardCount => 2;

        public override bool ValidateContext(SkillContext ctx)
        {
            if (!base.ValidateContext(ctx)) return false;
            foreach (var c in ctx.SelectedCards) if (c.Suit != CardSuit.Heart) return false;
            return true;
        }

        public override bool Execute(SkillContext ctx)
        {
            if (!ValidateContext(ctx)) return false;
            DiscardAll(ctx.Self.Hand, ctx.SelectedCards);
            ctx.Self.CharacterSkillUsed = true;

            ctx.Self.PreSettleEffectsThisAct.Add(battle =>
            {
                foreach (var slot in battle.Slots)
                {
                    void Apply(List<CardModel> cs)
                    { foreach (var c in cs) if (c.EffectivePoint <= 7) c.PointOverride = 0; }
                    Apply(slot.RegulatorCards);
                    Apply(slot.LiberatorCards);
                }
            });
            return true;
        }
    }

    /// <summary>Scholar: bring opposing cards within three points of the discard to its value.</summary>
    public class ScholarSkill : CharacterSkillBase
    {
        public override string CharacterId => "R_Scholar";
        public override Faction Faction => Faction.Liberator;
        public override BattlePhase TriggerPhase => BattlePhase.Deploy;
        public override int RequiredDiscardCount => 1;

        public override bool Execute(SkillContext ctx)
        {
            if (!ValidateContext(ctx)) return false;
            int target = ctx.SelectedCards[0].RawPoint;
            DiscardAll(ctx.Self.Hand, ctx.SelectedCards);
            ctx.Self.CharacterSkillUsed = true;

            ctx.Self.PreSettleEffectsThisAct.Add(battle =>
            {
                foreach (var slot in battle.Slots)
                    foreach (var c in slot.GetCards(Faction.Regulator))
                        if (Math.Abs(c.EffectivePoint - target) <= 3) c.PointOverride = target;
            });
            return true;
        }
    }

    /// <summary>Rebel: move the lowest opposing Lure card to the chosen slot at settlement.</summary>
    public class RebelSkill : CharacterSkillBase
    {
        public override string CharacterId => "R_Rebel";
        public override Faction Faction => Faction.Liberator;
        public override BattlePhase TriggerPhase => BattlePhase.Deploy;
        public override int RequiredDiscardCount => 0;
        public override bool NeedsTargetSlot => true;

        public override bool Execute(SkillContext ctx)
        {
            if (!ValidateContext(ctx)) return false;
            ctx.Self.CharacterSkillUsed = true;
            var target = ctx.TargetSlot;

            ctx.Self.PreSettleEffectsThisAct.Add(battle =>
            {
                CardModel smallest = null;
                SlotModel from = null;
                foreach (var slot in battle.Slots)
                    foreach (var c in slot.GetCards(Faction.Regulator))
                    {
                        if (!c.IsLocked) continue;
                        if (smallest == null || c.EffectivePoint < smallest.EffectivePoint)
                        { smallest = c; from = slot; }
                    }
                if (smallest != null && from != null)
                {
                    from.RegulatorCards.Remove(smallest);
                    target.LiberatorCards.Add(smallest);
                }
            });
            return true;
        }
    }

    /// <summary>Expat: spend three diamonds to gain five cards.</summary>
    public class ExpatSkill : CharacterSkillBase
    {
        public override string CharacterId => "R_Expat";
        public override Faction Faction => Faction.Liberator;
        public override BattlePhase TriggerPhase => BattlePhase.Deploy;
        public override int RequiredDiscardCount => 3;

        public override bool ValidateContext(SkillContext ctx)
        {
            if (!base.ValidateContext(ctx)) return false;
            foreach (var c in ctx.SelectedCards) if (c.Suit != CardSuit.Diamond) return false;
            return true;
        }

        public override bool Execute(SkillContext ctx)
        {
            if (!ValidateContext(ctx)) return false;
            DiscardAll(ctx.Self.Hand, ctx.SelectedCards);
            ctx.Self.CharacterSkillUsed = true;

            var rng = new Random();
            for (int i = 0; i < 5; i++)
            {
                if (ctx.Battle.Deck != null && ctx.Battle.Deck.Count > 0)
                    ctx.Self.Hand.Add(ctx.Battle.Deck.Dequeue());
                else
                    ctx.Self.Hand.Add(new CardModel
                    {
                        Uid = $"expat-rand-{Guid.NewGuid():N}",
                        Suit = (CardSuit)rng.Next(0, 4),
                        Rank = (CardRank)rng.Next(1, 14),
                        IsRevealed = true
                    });
            }
            return true;
        }
    }
}
