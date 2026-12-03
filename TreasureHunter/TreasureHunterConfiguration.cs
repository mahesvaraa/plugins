using System.Collections.Generic;

namespace TreasureHunter
{
    public class TreasureHunterConfiguration
    {
        public int TreasureCount { get; set; } = 100;
        public ushort DiggingItemId { get; set; } = 1033;
        public int DiggingHitsRequired { get; set; } = 5;
        public ushort MinDistanceEffectId { get; set; } = 128;
        public ushort DirectHitEffectId { get; set; } = 12;
        public ushort ChestBarricadeId { get; set; } = 367;
        public float NearDistance { get; set; } = 15f;
        public float DirectDistance { get; set; } = 4f;

        public SpawnSettings Spawn { get; set; } = new SpawnSettings();
        public List<LootItem> LootTable { get; set; } = new List<LootItem>();
    }

    public class SpawnSettings
    {
        public float MinX { get; set; } = -2000f;
        public float MaxX { get; set; } = 2000f;
        public float MinZ { get; set; } = -2000f;
        public float MaxZ { get; set; } = 2000f;
        public float RaycastHeight { get; set; } = 500f;
        public int MaxSpawnAttempts { get; set; } = 50;
    }

    public class LootItem
    {
        public ushort ItemId { get; set; }
        public double Chance { get; set; }
        public int MinAmount { get; set; } = 1;
        public int MaxAmount { get; set; } = 1;
    }
}
