using System;

namespace UnturnedMasterControl.Models
{
    public class ZombieSettings
    {
        public string _Description { get; set; } = "Zombie global parameters and multipliers.";

        /// <summary>Multiplier for zombie maximum health.</summary>
        public float HealthMultiplier { get; set; } = 1.0f;

        /// <summary>Multiplier for damage dealt by zombies.</summary>
        public float DamageMultiplier { get; set; } = 1.0f;

        /// <summary>Multiplier for zombie movement speed.</summary>
        public float SpeedMultiplier { get; set; } = 1.0f;

        /// <summary>Multiplier for zombie detection radius.</summary>
        public float DetectionRadiusMultiplier { get; set; } = 1.0f;

        /// <summary>Time in seconds for zombies to respawn during the day.</summary>
        public float RespawnDayTime { get; set; } = 360f;

        /// <summary>Time in seconds for zombies to respawn during the night.</summary>
        public float RespawnNightTime { get; set; } = 30f;
        public float SpawnChance { get; set; } = 1.0f;
        public uint MinDrops { get; set; } = 1;
        public uint MaxDrops { get; set; } = 1;
        public bool CanTargetBarricades { get; set; } = true;
        public bool CanTargetStructures { get; set; } = true;
        public bool CanTargetVehicles { get; set; } = true;

        // Specific types
        public TypeSettings Normal { get; set; } = new();
        public TypeSettings Mega { get; set; } = new();
        public TypeSettings Crawler { get; set; } = new();
        public TypeSettings Sprinter { get; set; } = new();

        public class TypeSettings
        {
            public float HealthMultiplier { get; set; } = 1.0f;
            public float DamageMultiplier { get; set; } = 1.0f;
            public float SpeedMultiplier { get; set; } = 1.0f;
        }
    }
}
