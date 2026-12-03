namespace GlobalStalkerZombie.Configuration
{
    public class StalkerPluginConfiguration
    {
        // Standard Stalker
        public float MovementSpeed { get; set; } = 6.0f;
        public float SpawnDistanceBehind { get; set; } = 20.0f;
        public byte DefaultBound { get; set; } = 0;
        public string ZombieSpeciality { get; set; } = "NORMAL";
        public float AlertIntervalSeconds { get; set; } = 0.5f;
        public float AutoTeleportDistance { get; set; } = 250.0f;
        public bool AutoTeleportEnabled { get; set; } = true;
        public bool DebugLogging { get; set; } = true;

        // Mega Boss & Minions (Boss Event)
        public string BossSpeciality { get; set; } = "BOSS_ALL";
        public ushort BossHealth { get; set; } = 5000;
        public float BossMovementSpeed { get; set; } = 5.5f;
        public float BossSpawnDistanceBehind { get; set; } = 25.0f;
        public int MinionCount { get; set; } = 4;
        public string MinionSpeciality { get; set; } = "SPRINTER";
        public float MinionMovementSpeed { get; set; } = 7.0f;
        public float MinionSpawnRadius { get; set; } = 6.0f;
    }
}
