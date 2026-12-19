using System;
using System.Collections.Generic;
using PokerKing.Models;
using UnityEngine;

namespace PokerKing.FightingSceneNS.Logic.SlotRules
{
    /// <summary>
    /// Discovers <see cref="ISlotRule"/> implementations by reflection on first use.
    /// Rules are grouped under Act1, Act2 and Act3.
    /// </summary>
    public static class SlotRuleRegistry
    {
        private static readonly Dictionary<string, ISlotRule> _byId = new Dictionary<string, ISlotRule>();
        private static readonly Dictionary<ActNumber, List<ISlotRule>> _byAct = new Dictionary<ActNumber, List<ISlotRule>>();
        private static bool _initialized;

        public static void EnsureInitialized()
        {
            if (_initialized) return;
            _initialized = true;

            try
            {
                var assembly = typeof(ISlotRule).Assembly;
                foreach (var t in assembly.GetTypes())
                {
                    if (t.IsAbstract || t.IsInterface) continue;
                    if (!typeof(ISlotRule).IsAssignableFrom(t)) continue;

                    if (Activator.CreateInstance(t) is ISlotRule rule)
                    {
                        Register(rule);
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[SlotRuleRegistry] Init failed: {e}");
            }
        }

        public static void Register(ISlotRule rule)
        {
            if (rule == null || string.IsNullOrEmpty(rule.RuleId)) return;
            _byId[rule.RuleId] = rule;
            if (!_byAct.TryGetValue(rule.Act, out var list))
            {
                list = new List<ISlotRule>();
                _byAct[rule.Act] = list;
            }
            list.Add(rule);
        }

        public static ISlotRule Get(string ruleId)
        {
            EnsureInitialized();
            _byId.TryGetValue(ruleId, out var rule);
            return rule;
        }

        public static List<ISlotRule> GetByAct(ActNumber act)
        {
            EnsureInitialized();
            return _byAct.TryGetValue(act, out var list) ? list : new List<ISlotRule>();
        }

        public static ISlotRule GetFixed(ActNumber act)
        {
            EnsureInitialized();
            if (!_byAct.TryGetValue(act, out var list) || list == null) return null;
            ISlotRule best = null;
            foreach (var r in list)
            {
                if (!r.IsFixed) continue;
                if (best == null || string.CompareOrdinal(r.RuleId, best.RuleId) < 0) best = r;
            }
            return best;
        }
    }
}
