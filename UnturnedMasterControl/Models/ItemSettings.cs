using System;

namespace UnturnedMasterControl.Models
{
    public class ItemSettings
    {
        public string _Description { get; set; } = "Item and weapon parameters and multipliers.";

        /// <summary>Multiplier for item/weapon damage.</summary>
        public float DamageMultiplier { get; set; } = 1.0f;

        /// <summary>Multiplier for item/weapon range.</summary>
        public float RangeMultiplier { get; set; } = 1.0f;

        /// <summary>Multiplier for item use speed.</summary>
        public float UseSpeedMultiplier { get; set; } = 1.0f;

        /// <summary>Multiplier for magazine capacity.</summary>
        public float MagazineCapacityMultiplier { get; set; } = 1.0f;

        /// <summary>Multiplier for item durability loss.</summary>
        public float DurabilityMultiplier { get; set; } = 1.0f;

        /// <summary>Multiplier for item spawn chances.</summary>
        public float SpawnChanceMultiplier { get; set; } = 1.0f;
    }
}
