using System;

namespace UnturnedMasterControl.Models
{
    public class ResourceSettings
    {
        public string _Description { get; set; } = "Natural resource (trees, ores, etc.) parameters.";

        /// <summary>Multiplier for amount of items dropped from resources.</summary>
        public float DropAmountMultiplier { get; set; } = 1.0f;

        /// <summary>Multiplier for resource harvesting speed.</summary>
        public float HarvestSpeedMultiplier { get; set; } = 1.0f;

        /// <summary>Multiplier for resource respawn timer.</summary>
        public float RespawnTimerMultiplier { get; set; } = 1.0f;
    }
}
