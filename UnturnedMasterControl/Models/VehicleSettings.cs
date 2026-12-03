using System;

namespace UnturnedMasterControl.Models
{
    public class VehicleSettings
    {
        public string _Description { get; set; } = "Vehicle global parameters and multipliers.";

        /// <summary>Multiplier for vehicle fuel capacity or consumption rate.</summary>
        public float FuelMultiplier { get; set; } = 1.0f;

        /// <summary>Multiplier for vehicle movement speed.</summary>
        public float SpeedMultiplier { get; set; } = 1.0f;

        /// <summary>Multiplier for vehicle maximum health.</summary>
        public float HealthMultiplier { get; set; } = 1.0f;

        /// <summary>Multiplier for damage taken/dealt by vehicle collisions.</summary>
        public float CollisionDamageMultiplier { get; set; } = 1.0f;

        /// <summary>Chance for vehicles to spawn.</summary>
        public float SpawnChance { get; set; } = 1.0f;

        /// <summary>Maximum number of vehicles on the map.</summary>
        public int MaxVehicles { get; set; } = 50;
    }
}
