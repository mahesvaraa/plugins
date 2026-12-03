using System.Collections.Generic;

namespace WoundedState
{
    public class WoundedStateConfiguration
    {
        public float SpeedMultiplier { get; set; } = 0.33f;
        public float HealthLossRate { get; set; } = 5.0f;
        public float DamageMultiplierWhileDowned { get; set; } = 1.5f;
        public List<ushort> MedicalItemIds { get; set; } = new List<ushort>();
        public ushort BloodEffectId { get; set; } = 122;
        public float BloodTrailIntervalSeconds { get; set; } = 2.0f;
        public ushort DownedSoundEffectId { get; set; } = 122;
        public ushort RevivedSoundEffectId { get; set; } = 122;
        public ushort DownedAmbientSoundEffectId { get; set; } = 122;
        public float SelfReviveChance { get; set; } = 0.05f;
        public float SelfReviveCheckIntervalSeconds { get; set; } = 10.0f;
    }
}
