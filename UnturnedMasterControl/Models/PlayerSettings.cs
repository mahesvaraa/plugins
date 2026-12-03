using System;

namespace UnturnedMasterControl.Models
{
    public class PlayerSettings
    {
        public string _Description { get; set; } = "Player global parameters and multipliers.";

        /// <summary>Maximum health for players.</summary>
        public float MaxHealth { get; set; } = 100f;

        /// <summary>Maximum food/hunger for players.</summary>
        public float MaxFood { get; set; } = 100f;

        /// <summary>Maximum water/thirst for players.</summary>
        public float MaxWater { get; set; } = 100f;

        /// <summary>Maximum stamina for players.</summary>
        public float MaxStamina { get; set; } = 100f;

        /// <summary>Multiplier for experience gained by players.</summary>
        public float ExperienceMultiplier { get; set; } = 1.0f;

        /// <summary>Multiplier for reputation gained by players.</summary>
        public float ReputationMultiplier { get; set; } = 1.0f;

        /// <summary>Multiplier for player movement speed.</summary>
        public float SpeedMultiplier { get; set; } = 1.0f;

        /// <summary>Multiplier for player jump height.</summary>
        public float JumpMultiplier { get; set; } = 1.0f;

        /// <summary>Multiplier for fall damage received by players.</summary>
        public float FallDamageMultiplier { get; set; } = 1.0f;

        /// <summary>Multiplier for player health regeneration rate.</summary>
        public float RegenerationRate { get; set; } = 1.0f;

        /// <summary>Multiplier for damage dealt by players.</summary>
        public float DamageMultiplier { get; set; } = 1.0f;

        /// <summary>Multiplier for player weapon accuracy.</summary>
        public float AccuracyMultiplier { get; set; } = 1.0f;
    }
}
