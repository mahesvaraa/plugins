using System.Collections.Generic;

namespace RandomVaults
{
    public class RandomVaultsConfiguration
    {
        public int VaultsCount { get; set; } = 20;
        public int UpdateIntervalMinutes { get; set; } = 60;
        public ushort VaultBarricadeId { get; set; } = 328; // Metal Locker
        public float VaultHealth { get; set; } = 1000f;
        
        public SpawnSettings Spawn { get; set; } = new SpawnSettings();
        public List<LootItem> LootTable { get; set; } = new List<LootItem>()
        {
            new LootItem { ItemId = 17, Chance = 0.5, MinAmount = 1, MaxAmount = 5 }, // Military Magazine
            new LootItem { ItemId = 363, Chance = 0.1, MinAmount = 1, MaxAmount = 1 }, // Maplestrike
            new LootItem { ItemId = 81, Chance = 0.3, MinAmount = 2, MaxAmount = 4 }  // MRE
        };
        public MessageSettings Messages { get; set; } = new MessageSettings();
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

    public class MessageSettings
    {
        public bool AnnounceSpawn { get; set; } = true;
        public bool AnnounceDestruction { get; set; } = true;
    }
}
