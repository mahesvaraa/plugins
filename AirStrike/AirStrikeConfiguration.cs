using System;

namespace AirStrike
{
    public class AirStrikeConfiguration
    {
        public float PlaneHeight { get; set; } = 150f;
        public float PlaneSpeed { get; set; } = 100f;
        public float PlaneDistance { get; set; } = 2048f;
        public int RocketCount { get; set; } = 5;
        public float RocketInterval { get; set; } = 0.5f;
        public float RocketSpread { get; set; } = 10f;
        public float RocketSpeedVertical { get; set; } = 80f;
        public float RocketInertiaMultiplier { get; set; } = 0.4f;
        public float RocketSpawnHeightOffset { get; set; } = 50f;
        public float RocketLifeTime { get; set; } = 15f;
        public ushort BinocularId { get; set; } = 333;
        public ushort RocketLauncherId { get; set; } = 519;
        public ushort TrailEffectId { get; set; } = 122;
        public float TrailEffectFrequency { get; set; } = 0.05f;
        public ushort CallEffectId { get; set; } = 92;
        public ushort TargetSmokeEffectId { get; set; } = 120;
        public ushort TargetMarkerEffectId { get; set; } = 128;
        public int TargetSmokeDuration { get; set; } = 10;
        public float InstantiationLag { get; set; } = 0.2f;
        public int UseLimit { get; set; } = 5;
        public float Cooldown { get; set; } = 30f;
        public string Permission { get; set; } = "airstrike.call";
    }
}
