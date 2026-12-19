using System;
using System.Collections.Generic;
using UnityEngine;

namespace PokerKing.FightingSceneNS.Logic.CharacterSkills
{
    /// <summary>
    /// Discovers character skills by reflection using the same pattern as the slot registry.
    /// </summary>
    public static class CharacterSkillRegistry
    {
        private static readonly Dictionary<string, ICharacterSkill> _byId = new Dictionary<string, ICharacterSkill>();
        private static bool _initialized;

        public static void EnsureInitialized()
        {
            if (_initialized) return;
            _initialized = true;
            try
            {
                var assembly = typeof(ICharacterSkill).Assembly;
                foreach (var t in assembly.GetTypes())
                {
                    if (t.IsAbstract || t.IsInterface) continue;
                    if (!typeof(ICharacterSkill).IsAssignableFrom(t)) continue;
                    if (Activator.CreateInstance(t) is ICharacterSkill skill)
                    {
                        _byId[skill.CharacterId] = skill;
                    }
                }
            }
            catch (Exception e) { Debug.LogError($"[CharacterSkillRegistry] {e}"); }
        }

        public static ICharacterSkill Get(string characterId)
        {
            EnsureInitialized();
            _byId.TryGetValue(characterId, out var skill);
            return skill;
        }
    }
}
