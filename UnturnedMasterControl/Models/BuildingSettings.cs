using System;

namespace UnturnedMasterControl.Models
{
    public class BuildingSettings
    {
        public string _Description { get; set; } = "Building, structure, and barricade parameters.";

        /// <summary>Multiplier for structure (floors, walls, etc.) maximum health.</summary>
        public float StructureHealthMultiplier { get; set; } = 1.0f;

        /// <summary>Multiplier for barricade (furniture, traps, etc.) maximum health.</summary>
        public float BarricadeHealthMultiplier { get; set; } = 1.0f;

        /// <summary>Multiplier for building speed.</summary>
        public float BuildSpeedMultiplier { get; set; } = 1.0f;

        /// <summary>Multiplier for resource requirements for crafting buildings.</summary>
        public float ResourceRequirementMultiplier { get; set; } = 1.0f;
    }
}
