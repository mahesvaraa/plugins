using System.Collections.Generic;

namespace GuardedAirdrop.Models
{
    public class GuardedAirdropConfig
    {
        public int AutoStartIntervalMinutes { get; set; } = 30;
        public int LockedDurationSeconds { get; set; } = 300;
        public int LootDurationSeconds { get; set; } = 300;
        public int RequiredBeaconsCount { get; set; } = 2;
        public int TimerBroadcastIntervalSeconds { get; set; } = 60;
        public ushort BeaconItemId { get; set; } = 1194;
        public ushort CrateBarricadeId { get; set; } = 1374;
        public float PlaneSpeed { get; set; } = 128.0f;
        public int MegaZombiesPerBeacon { get; set; } = 2;
        public bool UseCustomLoot { get; set; } = false;
        public int CustomLootMinItems { get; set; } = 6;
        public int CustomLootMaxItems { get; set; } = 12;
        public List<LootItemConfig> CustomLootTable { get; set; } = new List<LootItemConfig>();
    }

    public class LootItemConfig
    {
        public ushort ItemId { get; set; }
        public float Chance { get; set; } = 1.0f;
        public byte MinAmount { get; set; } = 1;
        public byte MaxAmount { get; set; } = 1;
    }
}

