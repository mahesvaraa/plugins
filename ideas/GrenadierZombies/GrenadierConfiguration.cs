using System;
using System.Collections.Generic;

namespace GrenadierZombies
{
    public class ZombieGrenadierSettings
    {
        public bool Enabled { get; set; } = true;

        // Locomotion style:
        // "Default"  = unchanged
        // "Sprinter" = fast sprint animation (Move_5)
        // "Crawler"  = crawling on ground (Move_4)
        // "Walk_0", "Walk_1", "Walk_2", "Walk_3" = specific walker styles
        public string MovementStyle { get; set; } = "Default";

        // Custom movement speed (0 = use default engine speed)
        public float MovementSpeed { get; set; } = 0f;

        // Chance of performing grenade attack (0.0 to 1.0)
        public float Chance { get; set; } = 1.0f;

        // Cooldown between grenade throws in seconds
        public float CooldownSeconds { get; set; } = 8.0f;

        // Distance limits from player to trigger grenade throw
        public float MinDistance { get; set; } = 3.0f;
        public float MaxDistance { get; set; } = 30.0f;

        // Animation to play before throw:
        // Spit (Acid_0), Boulder (Boulder_0), Charge (Electric_0), Stomp (Wind_0), Breath (Fire_0), Attack (Attack_0), Startle (Startle_0), Stun (Stun_0)
        public string Animation { get; set; } = "Boulder";

        // Grenade Type: Frag (timed fuse with bounce) or Impact (instant on contact)
        public GrenadeType GrenadeType { get; set; } = GrenadeType.Frag;

        // Throw speed in m/s
        public float ThrowForce { get; set; } = 22.0f;
        public float FuseSeconds { get; set; } = 1.8f;

        // Trail effect ID: 12 = sparks (Metal_Static), 120 = red smoke (Carepackage), 48 = tracer
        public ushort TrailEffectId { get; set; } = 12;
        public float TrailEffectFrequency { get; set; } = 0.06f;

        // Explosion Effect ID: 45 = Bomb_2 (powerful grenade explosion)
        public ushort ExplosionEffectId { get; set; } = 45;

        // Explosion damage & radius
        public float ExplosionRadius { get; set; } = 7.0f;
        public float PlayerDamage { get; set; } = 50.0f;
        public float ZombieDamage { get; set; } = 120.0f;
        public float BarricadeDamage { get; set; } = 200.0f;
        public float VehicleDamage { get; set; } = 150.0f;
    }

    public class GrenadierConfiguration
    {
        public bool Enabled { get; set; } = true;

        public Dictionary<string, ZombieGrenadierSettings> ZombieSettings { get; set; } = new Dictionary<string, ZombieGrenadierSettings>(StringComparer.OrdinalIgnoreCase)
        {
            ["ACID"] = new ZombieGrenadierSettings
            {
                Enabled = true,
                MovementStyle = "Default",
                Chance = 1.0f,
                CooldownSeconds = 6.0f,
                MinDistance = 3.0f,
                MaxDistance = 35.0f,
                Animation = "Spit",
                GrenadeType = GrenadeType.Frag,
                ThrowForce = 24.0f,
                FuseSeconds = 1.6f,
                TrailEffectId = 12,
                TrailEffectFrequency = 0.06f,
                ExplosionEffectId = 45,
                ExplosionRadius = 7.0f,
                PlayerDamage = 65.0f,
                ZombieDamage = 150.0f,
                BarricadeDamage = 250.0f,
                VehicleDamage = 200.0f
            },
            ["NORMAL"] = new ZombieGrenadierSettings
            {
                Enabled = true,
                MovementStyle = "Default",
                Chance = 1.0f,
                CooldownSeconds = 8.0f,
                MinDistance = 3.0f,
                MaxDistance = 30.0f,
                Animation = "Boulder",
                GrenadeType = GrenadeType.Frag,
                ThrowForce = 22.0f,
                FuseSeconds = 1.8f,
                TrailEffectId = 12,
                TrailEffectFrequency = 0.06f,
                ExplosionEffectId = 45,
                ExplosionRadius = 6.0f,
                PlayerDamage = 50.0f,
                ZombieDamage = 120.0f,
                BarricadeDamage = 200.0f,
                VehicleDamage = 150.0f
            }
        };
    }
}
