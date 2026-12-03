using System;
using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using GlobalStalkerZombie.Components;
using GlobalStalkerZombie.Configuration;
using Microsoft.Extensions.Logging;
using ILogger = Microsoft.Extensions.Logging.ILogger;
using SDG.NetTransport;
using SDG.Unturned;
using Steamworks;
using UnityEngine;

namespace GlobalStalkerZombie.Services
{
    public class StalkerZombieManager : IDisposable
    {
        public static StalkerZombieManager? Instance { get; private set; }

        private readonly StalkerPluginConfiguration m_Configuration;
        private readonly ILogger m_Logger;
        private readonly HashSet<ulong> m_LoadedClients = new();
        private readonly List<StalkerZombieComponent> m_ActiveStalkers = new();

        public IReadOnlyList<StalkerZombieComponent> ActiveStalkers => m_ActiveStalkers;
        public StalkerZombieComponent? BossStalker => m_ActiveStalkers.FirstOrDefault(s => s != null && s.IsActive && s.IsBoss);
        public Zombie? CurrentStalker => BossStalker?.Zombie ?? m_ActiveStalkers.FirstOrDefault(s => s != null && s.IsActive)?.Zombie;

        public byte? CurrentStalkerBound { get; private set; }
        public CSteamID CurrentTargetSteamId { get; private set; } = CSteamID.Nil;

        public bool IsStalkerActive =>
            m_ActiveStalkers.Any(s => s != null && s.IsActive && s.Zombie != null && !s.Zombie.isDead);

        public int ActiveCount =>
            m_ActiveStalkers.Count(s => s != null && s.IsActive && s.Zombie != null && !s.Zombie.isDead);

        public StalkerZombieManager(StalkerPluginConfiguration configuration, ILogger logger)
        {
            m_Configuration = configuration;
            m_Logger = logger;
            Instance = this;
        }

        public static bool IsStalkerBound(byte bound)
        {
            return Instance != null &&
                   Instance.CurrentStalkerBound.HasValue &&
                   Instance.CurrentStalkerBound.Value == bound;
        }

        public static bool HasClientLoadedBound(CSteamID steamId, byte bound)
        {
            return Instance != null &&
                   IsStalkerBound(bound) &&
                   Instance.m_LoadedClients.Contains(steamId.m_SteamID);
        }

        public void Initialize()
        {
            Provider.onEnemyConnected += OnEnemyConnected;
            Provider.onEnemyDisconnected += OnEnemyDisconnected;
            Player.onPlayerCreated += OnPlayerCreated;
            Player.onPlayerDestroyed += OnPlayerDestroyed;

            // Hook existing players if plugin is loaded mid-game
            foreach (var client in Provider.clients)
            {
                if (client?.player?.movement != null)
                {
                    client.player.movement.onBoundUpdated += OnPlayerBoundUpdated;
                }
            }

            m_Logger.LogInformation("StalkerZombieManager initialized and event handlers registered.");
        }

        public void Dispose()
        {
            Provider.onEnemyConnected -= OnEnemyConnected;
            Provider.onEnemyDisconnected -= OnEnemyDisconnected;
            Player.onPlayerCreated -= OnPlayerCreated;
            Player.onPlayerDestroyed -= OnPlayerDestroyed;

            foreach (var client in Provider.clients)
            {
                if (client?.player?.movement != null)
                {
                    client.player.movement.onBoundUpdated -= OnPlayerBoundUpdated;
                }
            }

            StopStalkerInternal();
            m_LoadedClients.Clear();
            Instance = null;
            m_Logger.LogInformation("StalkerZombieManager disposed.");
        }

        private void OnEnemyConnected(SteamPlayer steamPlayer)
        {
            if (steamPlayer?.player?.movement != null)
            {
                steamPlayer.player.movement.onBoundUpdated += OnPlayerBoundUpdated;
            }

            // Sync region to newly connected client once their level loads
            UniTask.Void(async () =>
            {
                await UniTask.Delay(1500);
                if (CurrentStalkerBound.HasValue && steamPlayer?.player != null)
                {
                    EnsureClientSynced(steamPlayer, CurrentStalkerBound.Value);
                }
            });
        }

        private void OnEnemyDisconnected(SteamPlayer steamPlayer)
        {
            if (steamPlayer?.player?.movement != null)
            {
                steamPlayer.player.movement.onBoundUpdated -= OnPlayerBoundUpdated;
            }

            if (steamPlayer?.playerID?.steamID != null)
            {
                m_LoadedClients.Remove(steamPlayer.playerID.steamID.m_SteamID);
            }
        }

        private void OnPlayerCreated(Player player)
        {
            if (player?.movement != null)
            {
                player.movement.onBoundUpdated += OnPlayerBoundUpdated;
            }
        }

        private void OnPlayerDestroyed(Player player)
        {
            if (player?.movement != null)
            {
                player.movement.onBoundUpdated -= OnPlayerBoundUpdated;
            }
        }

        /// <summary>
        /// When a player exits the stalker's home region (oldBound == CurrentStalkerBound),
        /// Unturned's client locally calls regions[oldBound].destroy() and sets isNetworked = false!
        /// We wait 2 frames for client cleanup to finish, then re-send the region and alive packets for all active stalkers.
        /// </summary>
        private void OnPlayerBoundUpdated(Player player, byte oldBound, byte newBound)
        {
            if (!CurrentStalkerBound.HasValue)
                return;

            byte stalkerBound = CurrentStalkerBound.Value;
            if (oldBound != stalkerBound)
                return;

            ulong steamId = player.channel.owner.playerID.steamID.m_SteamID;
            m_LoadedClients.Remove(steamId);

            UniTask.Void(async () =>
            {
                await UniTask.SwitchToMainThread();
                await UniTask.DelayFrame(2);

                if (CurrentStalkerBound.HasValue && player != null && player.channel != null)
                {
                    var conn = player.channel.owner.transportConnection;
                    if (conn != null)
                    {
                        StalkerReflectionCache.SendZombiesToPlayer(conn, stalkerBound);
                        m_LoadedClients.Add(steamId);

                        if (player.movement?.loadedBounds != null && stalkerBound < player.movement.loadedBounds.Length)
                        {
                            player.movement.loadedBounds[stalkerBound].isZombiesLoaded = true;
                        }

                        // Re-send alive packet for every active stalker (boss + minions)
                        foreach (var stalker in m_ActiveStalkers)
                        {
                            if (stalker != null && stalker.IsActive && stalker.Zombie != null && !stalker.Zombie.isDead)
                            {
                                var z = stalker.Zombie;
                                ZombieManager.sendZombieAlive(
                                    z,
                                    z.type,
                                    (byte)z.speciality,
                                    z.shirt,
                                    z.pants,
                                    z.hat,
                                    z.gear,
                                    z.transform.position,
                                    MeasurementTool.angleToByte(z.transform.eulerAngles.y));
                            }
                        }

                        if (m_Configuration.DebugLogging)
                        {
                            m_Logger.LogInformation($"Re-synced bound {stalkerBound} ({m_ActiveStalkers.Count} stalkers) to player {player.channel.owner.playerID.characterName} after boundary exit.");
                        }
                    }
                }
            });
        }

        public void EnsureRegionSyncedForAllClients(byte bound)
        {
            foreach (var client in Provider.clients)
            {
                if (client?.player == null || client.transportConnection == null) continue;
                EnsureClientSynced(client, bound);
            }
        }

        public void EnsureClientSynced(SteamPlayer client, byte bound)
        {
            if (client?.player == null || client.transportConnection == null) return;

            ulong steamId = client.playerID.steamID.m_SteamID;

            if (client.player.movement != null && client.player.movement.bound == bound)
            {
                m_LoadedClients.Add(steamId);
            }
            else
            {
                bool sent = StalkerReflectionCache.SendZombiesToPlayer(client.transportConnection, bound);
                if (sent)
                {
                    m_LoadedClients.Add(steamId);
                    if (client.player.movement?.loadedBounds != null && bound < client.player.movement.loadedBounds.Length)
                    {
                        client.player.movement.loadedBounds[bound].isZombiesLoaded = true;
                    }
                }
            }
        }

        /// <summary>
        /// Spawns a single stalker zombie.
        /// </summary>
        public async UniTask<(bool success, string message)> SpawnStalkerAsync(Player targetPlayer)
        {
            await UniTask.SwitchToMainThread();

            if (!Level.isLoaded || ZombieManager.regions == null || ZombieManager.regions.Length == 0)
            {
                return (false, "Zombie regions are not available on this map.");
            }

            if (IsStalkerActive)
            {
                StopStalkerInternal();
            }

            byte stalkerBound = FindBestStalkerBound(1);
            var availableZombies = GetAvailableZombies(stalkerBound, 1);
            if (availableZombies.Count == 0)
            {
                return (false, $"No available zombies in region {stalkerBound}.");
            }

            CurrentStalkerBound = stalkerBound;
            CurrentTargetSteamId = targetPlayer.channel.owner.playerID.steamID;
            StalkerReflectionCache.RegionsWithPlayers?.Add(stalkerBound);

            EnsureRegionSyncedForAllClients(stalkerBound);

            Vector3 flatForward = targetPlayer.transform.forward;
            flatForward.y = 0f;
            if (flatForward.sqrMagnitude < 0.001f) flatForward = Vector3.forward;
            else flatForward.Normalize();

            Vector3 spawnPos = targetPlayer.transform.position - (flatForward * m_Configuration.SpawnDistanceBehind);
            spawnPos.y = LevelGround.getHeight(spawnPos) + 0.2f;

            EZombieSpeciality speciality = ParseSpeciality(m_Configuration.ZombieSpeciality);
            var stalker = SetupZombieAsStalker(
                availableZombies[0],
                stalkerBound,
                targetPlayer,
                spawnPos,
                speciality,
                m_Configuration.MovementSpeed,
                null,
                isBoss: false);

            if (stalker == null)
            {
                return (false, "Failed to setup stalker zombie.");
            }

            m_Logger.LogInformation($"Spawned Stalker Zombie (bound={stalkerBound}, id={availableZombies[0].id}) for player {targetPlayer.channel.owner.playerID.characterName} at {spawnPos}");
            return (true, $"Stalker zombie spawned in bound {stalkerBound} for {targetPlayer.channel.owner.playerID.characterName}!");
        }

        /// <summary>
        /// Spawns a Mega-Boss with a retinue of minions surrounding it!
        /// </summary>
        public async UniTask<(bool success, string message)> SpawnBossEventAsync(Player targetPlayer, int? customMinionCount = null)
        {
            await UniTask.SwitchToMainThread();

            if (!Level.isLoaded || ZombieManager.regions == null || ZombieManager.regions.Length == 0)
            {
                return (false, "Zombie regions are not available on this map.");
            }

            if (IsStalkerActive)
            {
                StopStalkerInternal();
            }

            int minionCount = customMinionCount ?? m_Configuration.MinionCount;
            if (minionCount < 0) minionCount = 0;
            int totalNeeded = 1 + minionCount;

            byte stalkerBound = FindBestStalkerBound(totalNeeded);
            var availableZombies = GetAvailableZombies(stalkerBound, totalNeeded);
            if (availableZombies.Count == 0)
            {
                return (false, $"No available zombies in region {stalkerBound}.");
            }

            CurrentStalkerBound = stalkerBound;
            CurrentTargetSteamId = targetPlayer.channel.owner.playerID.steamID;
            StalkerReflectionCache.RegionsWithPlayers?.Add(stalkerBound);

            EnsureRegionSyncedForAllClients(stalkerBound);

            Vector3 flatForward = targetPlayer.transform.forward;
            flatForward.y = 0f;
            if (flatForward.sqrMagnitude < 0.001f) flatForward = Vector3.forward;
            else flatForward.Normalize();

            Vector3 bossSpawnPos = targetPlayer.transform.position - (flatForward * m_Configuration.BossSpawnDistanceBehind);
            bossSpawnPos.y = LevelGround.getHeight(bossSpawnPos) + 0.2f;

            // 1. Spawn the Mega Boss
            Zombie bossZombie = availableZombies[0];
            EZombieSpeciality bossSpec = ParseSpeciality(m_Configuration.BossSpeciality);
            if (!bossSpec.IsBoss() && bossSpec != EZombieSpeciality.MEGA)
            {
                bossSpec = EZombieSpeciality.BOSS_ALL;
            }

            SetupZombieAsStalker(
                bossZombie,
                stalkerBound,
                targetPlayer,
                bossSpawnPos,
                bossSpec,
                m_Configuration.BossMovementSpeed,
                m_Configuration.BossHealth,
                isBoss: true);

            // 2. Spawn Minions in a perimeter around the Boss
            int actualMinions = Mathf.Min(minionCount, availableZombies.Count - 1);
            EZombieSpeciality minionSpec = ParseSpeciality(m_Configuration.MinionSpeciality);
            float radius = m_Configuration.MinionSpawnRadius;

            for (int i = 0; i < actualMinions; i++)
            {
                Zombie minionZombie = availableZombies[i + 1];
                float angle = (i * 360f / Mathf.Max(1, actualMinions)) * Mathf.Deg2Rad;
                Vector3 offset = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
                Vector3 minionPos = bossSpawnPos + offset;
                minionPos.y = LevelGround.getHeight(minionPos) + 0.2f;

                SetupZombieAsStalker(
                    minionZombie,
                    stalkerBound,
                    targetPlayer,
                    minionPos,
                    minionSpec,
                    m_Configuration.MinionMovementSpeed,
                    null,
                    isBoss: false);
            }

            m_Logger.LogInformation($"Spawned Boss Event (bound={stalkerBound}) with 1 Boss ({bossSpec}, {m_Configuration.BossHealth} HP) and {actualMinions} Minions for {targetPlayer.channel.owner.playerID.characterName}!");
            return (true, $"Mega-Boss ({bossSpec}, {m_Configuration.BossHealth} HP) with {actualMinions} minions spawned for {targetPlayer.channel.owner.playerID.characterName}!");
        }

        private StalkerZombieComponent? SetupZombieAsStalker(
            Zombie selectedZombie,
            byte stalkerBound,
            Player targetPlayer,
            Vector3 spawnPos,
            EZombieSpeciality speciality,
            float speed,
            ushort? customHealth,
            bool isBoss)
        {
            var currentSeeker = StalkerReflectionCache.GetZombieSeeker(selectedZombie);
            var existingStalkerComp = selectedZombie.gameObject.GetComponent<StalkerZombieComponent>();
            IUnturnedPathfindingMovementComponentInterface? origSeeker = existingStalkerComp?.OriginalSeeker;

            if (currentSeeker is not FreeRoamZombieMovement)
            {
                origSeeker = currentSeeker;
                if (currentSeeker is Behaviour b)
                {
                    b.enabled = false;
                }
            }

            var freeRoam = selectedZombie.gameObject.GetComponent<FreeRoamZombieMovement>()
                           ?? selectedZombie.gameObject.AddComponent<FreeRoamZombieMovement>();
            freeRoam.enabled = true;
            freeRoam.Speed = speed;

            Transform? targetTransform = (origSeeker != null && origSeeker.TargetTransform != null)
                ? origSeeker.TargetTransform
                : StalkerReflectionCache.GetZombieTarget(selectedZombie);

            freeRoam.TargetTransform = targetTransform;
            StalkerReflectionCache.SetZombieSeeker(selectedZombie, freeRoam);

            // Reposition and revive
            var cc = selectedZombie.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            selectedZombie.transform.position = spawnPos;
            if (cc != null) cc.enabled = true;

            selectedZombie.isDead = false;
            selectedZombie.tellSpeciality(speciality);
            selectedZombie.isUpdated = true;
            if (ZombieManager.regions != null && stalkerBound < ZombieManager.regions.Length)
            {
                ZombieManager.regions[stalkerBound].updates++;
            }

            // Always send sendZombieAlive so all clients (including remote) position and activate the model
            ZombieManager.sendZombieAlive(
                selectedZombie,
                selectedZombie.type,
                (byte)speciality,
                selectedZombie.shirt,
                selectedZombie.pants,
                selectedZombie.hat,
                selectedZombie.gear,
                spawnPos,
                MeasurementTool.angleToByte(targetPlayer.transform.eulerAngles.y));

            // Override health after revive/tellAlive
            if (customHealth.HasValue && customHealth.Value > 0)
            {
                StalkerReflectionCache.SetZombieHealth(selectedZombie, customHealth.Value);
            }

            var stalkerComp = existingStalkerComp ?? selectedZombie.gameObject.AddComponent<StalkerZombieComponent>();
            stalkerComp.Initialize(
                selectedZombie,
                targetPlayer.channel.owner.playerID.steamID,
                origSeeker,
                m_Configuration.AlertIntervalSeconds,
                m_Configuration.AutoTeleportEnabled,
                m_Configuration.AutoTeleportDistance,
                isBoss);

            selectedZombie.alert(targetPlayer);
            StalkerReflectionCache.SetZombieTicking(selectedZombie, true);

            m_ActiveStalkers.Add(stalkerComp);
            return stalkerComp;
        }

        public async UniTask<(bool success, string message)> StopStalkerAsync()
        {
            await UniTask.SwitchToMainThread();

            if (!IsStalkerActive && m_ActiveStalkers.Count == 0)
            {
                return (false, "No active stalker zombies to stop.");
            }

            int count = m_ActiveStalkers.Count;
            StopStalkerInternal();
            return (true, $"Stopped and cleaned up {count} stalker zombie(s).");
        }

        private void StopStalkerInternal()
        {
            foreach (var stalker in m_ActiveStalkers)
            {
                if (stalker != null)
                {
                    stalker.Cleanup();

                    if (stalker.Zombie != null && !stalker.Zombie.isDead)
                    {
                        ZombieManager.sendZombieDead(stalker.Zombie, Vector3.up);
                    }
                }
            }
            m_ActiveStalkers.Clear();

            if (CurrentStalkerBound.HasValue)
            {
                byte bound = CurrentStalkerBound.Value;
                if (ZombieManager.regions != null && bound < ZombieManager.regions.Length)
                {
                    if (ZombieManager.regions[bound].PlayerCountInRegion <= 0)
                    {
                        StalkerReflectionCache.RegionsWithPlayers?.Remove(bound);
                    }
                }
            }

            CurrentStalkerBound = null;
            CurrentTargetSteamId = CSteamID.Nil;
            m_LoadedClients.Clear();
        }

        public void OnStalkerDied(StalkerZombieComponent component)
        {
            if (component == null) return;

            if (component.IsBoss)
            {
                m_Logger.LogInformation("The Mega-Boss was defeated!");
            }
            else
            {
                m_Logger.LogInformation("A stalker minion was killed.");
            }

            // If all stalkers are dead, clean up bound state
            if (!IsStalkerActive)
            {
                m_Logger.LogInformation("All stalker zombies in the group are dead. Cleaning up.");
                StopStalkerInternal();
            }
        }

        private List<Zombie> GetAvailableZombies(byte bound, int requiredCount)
        {
            var result = new List<Zombie>();
            if (ZombieManager.regions == null || bound >= ZombieManager.regions.Length)
                return result;

            var region = ZombieManager.regions[bound];
            if (region?.zombies == null) return result;

            // 1. Dead zombies first
            foreach (var z in region.zombies)
            {
                if (z != null && z.isDead && !IsZombieActiveStalker(z))
                {
                    result.Add(z);
                    if (result.Count >= requiredCount) return result;
                }
            }

            // 2. Alive zombies not currently assigned
            foreach (var z in region.zombies)
            {
                if (z != null && !z.isDead && !IsZombieActiveStalker(z))
                {
                    result.Add(z);
                    if (result.Count >= requiredCount) return result;
                }
            }

            return result;
        }

        private bool IsZombieActiveStalker(Zombie zombie)
        {
            return m_ActiveStalkers.Any(s => s != null && s.Zombie == zombie && s.IsActive);
        }

        private byte FindBestStalkerBound(int minZombiesNeeded = 1)
        {
            if (ZombieManager.regions == null || ZombieManager.regions.Length == 0) return 0;

            byte defaultBound = m_Configuration.DefaultBound;
            if (defaultBound < ZombieManager.regions.Length &&
                ZombieManager.regions[defaultBound]?.zombies != null &&
                ZombieManager.regions[defaultBound].zombies.Count >= minZombiesNeeded)
            {
                return defaultBound;
            }

            // Find region with sufficient zombies, preferring the one with the most zombies
            byte bestBound = 0;
            int maxCount = -1;
            for (byte i = 0; i < ZombieManager.regions.Length; i++)
            {
                var r = ZombieManager.regions[i];
                if (r?.zombies != null)
                {
                    if (r.zombies.Count > maxCount)
                    {
                        maxCount = r.zombies.Count;
                        bestBound = i;
                    }
                }
            }

            return bestBound;
        }

        private static EZombieSpeciality ParseSpeciality(string specialityName)
        {
            if (Enum.TryParse<EZombieSpeciality>(specialityName, true, out var spec))
            {
                return spec;
            }
            return EZombieSpeciality.NORMAL;
        }
    }
}
