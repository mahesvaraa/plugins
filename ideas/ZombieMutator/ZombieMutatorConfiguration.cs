using System.Collections.Generic;

namespace ZombieMutator
{
    public class AbilitySettings
    {
        public bool AllowSpecialAttacks { get; set; } = true;
        public float AttackCooldownMin { get; set; } = 5.0f;
        public float AttackCooldownMax { get; set; } = 11.0f;
        public Dictionary<string, int> Weights { get; set; } = new Dictionary<string, int>
        {
            ["None"] = 25,
            ["FireBreath"] = 18,
            ["Lightning"] = 16,
            ["Boulder"] = 15,
            ["Stomp"] = 14,
            ["Spit"] = 12
        };
    }

    public class ZombieMutatorConfiguration
    {
        public bool Enabled { get; set; } = true;
        public float MutationChance { get; set; } = 0.85f;

        // Global ambient modifiers:
        public float RadioactiveZoneChance { get; set; } = 0.35f;
        public bool AlwaysFullMoonRedEyes { get; set; } = false;

        public Dictionary<string, int> VisualWeights { get; set; } = new Dictionary<string, int>
        {
            // Standard / Regular:
            ["NORMAL"] = 30,
            ["BURNER"] = 12,
            ["ACID"] = 10,
            ["FLANKER_STALK"] = 10,
            ["FLANKER_FRIENDLY"] = 5,
            ["SPIRIT"] = 8,
            ["DL_RED_VOLATILE"] = 10,
            ["DL_BLUE_VOLATILE"] = 8,

            // All Bosses set to weight 1 by default:
            ["MEGA"] = 1,
            ["BOSS_MAGMA"] = 1,
            ["BOSS_SPIRIT"] = 1,
            ["BOSS_NUCLEAR"] = 1,
            ["BOSS_ELECTRIC"] = 1,
            ["BOSS_FIRE"] = 1,
            ["BOSS_WIND"] = 1,
            ["BOSS_ALL"] = 1,
            ["BOSS_ELVER_STOMPER"] = 1,
            ["BOSS_KUWAIT"] = 1,
            ["BOSS_BUAK_FINAL"] = 1,
            ["BOSS_BUAK_FIRE"] = 1,
            ["BOSS_BUAK_WIND"] = 1,
            ["BOSS_BUAK_ELECTRIC"] = 1
        };

        public Dictionary<string, int> LocomotionWeights { get; set; } = new Dictionary<string, int>
        {
            ["Walker"] = 45,
            ["Sprinter"] = 40,
            ["Crawler"] = 15
        };

        public AbilitySettings Abilities { get; set; } = new AbilitySettings();
    }
}
