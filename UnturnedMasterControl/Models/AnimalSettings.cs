using System;

namespace UnturnedMasterControl.Models
{
    public class AnimalSettings
    {
        public string _Description { get; set; } = "Animal global parameters and multipliers.";

        /// <summary>Multiplier for animal maximum health.</summary>
        public float HealthMultiplier { get; set; } = 1.0f;

        /// <summary>Multiplier for damage dealt by animals.</summary>
        public float DamageMultiplier { get; set; } = 1.0f;

        /// <summary>Multiplier for animal movement speed.</summary>
        public float SpeedMultiplier { get; set; } = 1.0f;

        /// <summary>Multiplier for animal detection radius.</summary>
        public float DetectionRadiusMultiplier { get; set; } = 1.0f;

        /// <summary>Multiplier for animal loot drop chances.</summary>
        public float LootChanceMultiplier { get; set; } = 1.0f;
    }
}
