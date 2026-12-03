using System;
using System.Collections.Generic;

namespace TornadoEvent.Models
{
    [Serializable]
    public class TornadoEffectEntry
    {
        public ushort EffectId { get; set; }
        public string EffectGuid { get; set; }
        public float Weight { get; set; } = 10.0f;
        public float MinScale { get; set; } = 1.0f;
        public float MaxScale { get; set; } = 2.0f;
        public bool GroundOnly { get; set; } = false;
    }

    [Serializable]
    public class TornadoConfig
    {
        public float DurationSeconds { get; set; } = 180f;
        public float MoveSpeed { get; set; } = 4.5f;
        public float Radius { get; set; } = 28f;
        public float Height { get; set; } = 35f;
        public float PullStrength { get; set; } = 20f;
        public float UpwardForce { get; set; } = 15f;
        public float DamagePerSecond { get; set; } = 20f;
        public float ParticleSpawnRateHz { get; set; } = 10f;
        public int ParticlesPerTick { get; set; } = 3;
        public int AutoStartIntervalMinutes { get; set; } = 45;
        public bool ThrowVehicles { get; set; } = true;
        public bool CauseBleedingAndFractures { get; set; } = true;

        public List<TornadoEffectEntry> Effects { get; set; } = new List<TornadoEffectEntry>();

        public static List<TornadoEffectEntry> GetDefaultEffects()
        {
            return new List<TornadoEffectEntry>
            {
                new TornadoEffectEntry { EffectId = 34, Weight = 50f, MinScale = 1.2f, MaxScale = 2.5f },
                new TornadoEffectEntry { EffectId = 134, Weight = 25f, MinScale = 1.0f, MaxScale = 2.0f },
                new TornadoEffectEntry { EffectId = 15, Weight = 15f, MinScale = 1.0f, MaxScale = 1.8f },
                new TornadoEffectEntry { EffectId = 19, Weight = 10f, MinScale = 0.8f, MaxScale = 1.4f }
            };
        }
    }
}
