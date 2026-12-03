using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using SDG.Unturned;
using UnityEngine;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OpenMod.API.Ioc;
using OpenMod.API.Plugins;
using OpenMod.Core.Helpers;
using OpenMod.Unturned.Plugins;
using Cysharp.Threading.Tasks;
using SDG.Framework.Water;

namespace RandomVaults
{
    [Service]
    public interface IVaultManager
    {
        UniTask InitializeAsync(string workingDirectory);
        void Shutdown();
        UniTask UpdateVaultsAsync();
        void ClearAllVaults();
        void RespawnAllVaults();
        bool IsVault(uint instanceID);
    }

    [PluginServiceImplementation(Lifetime = ServiceLifetime.Singleton)]
    public class VaultManager : IVaultManager
    {
        private readonly IConfiguration m_Configuration;
        private readonly ILogger<VaultManager> m_Logger;
        private readonly IVaultStorage m_Storage;
        private readonly ILootGenerator m_LootGenerator;
        private System.Timers.Timer m_Timer;

        public VaultManager(
            IConfiguration configuration,
            ILogger<VaultManager> logger,
            IVaultStorage storage,
            ILootGenerator lootGenerator)
        {
            m_Configuration = configuration;
            m_Logger = logger;
            m_Storage = storage;
            m_LootGenerator = lootGenerator;
        }

        public async UniTask InitializeAsync(string workingDirectory)
        {
            await m_Storage.LoadAsync(workingDirectory);
            
            var config = m_Configuration.Get<RandomVaultsConfiguration>();
            if (config != null)
            {
                m_Timer = new System.Timers.Timer();
                m_Timer.Interval = config.UpdateIntervalMinutes * 60 * 1000;
                m_Timer.AutoReset = true;
                m_Timer.Elapsed += async (s, e) => await UpdateVaultsAsync();
                m_Timer.Start();
            }

            // Subscribe to damage event to handle custom item drop height
            BarricadeManager.onDamageBarricadeRequested += OnDamageBarricadeRequested;

            await UpdateVaultsAsync();
        }

        public void Shutdown()
        {
            if (m_Timer != null)
            {
                m_Timer.Stop();
                m_Timer.Dispose();
                m_Timer = null;
            }

            BarricadeManager.onDamageBarricadeRequested -= OnDamageBarricadeRequested;
        }

        private void OnDamageBarricadeRequested(Steamworks.CSteamID instigatorSteamID, Transform barricadeTransform, ref ushort pendingTotalDamage, ref bool shouldAllow, EDamageOrigin damageOrigin)
        {
            if (barricadeTransform == null) return;

            var drop = BarricadeManager.FindBarricadeByRootTransform(barricadeTransform);
            if (drop == null) return;

            if (!IsVault(drop.instanceID)) return;

            // Check if this damage will destroy the vault
            if (drop.serversideData.barricade.health <= pendingTotalDamage)
            {
                var storage = barricadeTransform.GetComponent<InteractableStorage>();
                if (storage != null && storage.items != null)
                {
                    m_Logger.LogInformation($"Vault {drop.instanceID} is being destroyed. Dropping items at adjusted height.");

                    // Manually drop items higher up
                    Vector3 dropPos = barricadeTransform.position + new Vector3(0, 1.5f, 0);
                    
                    for (byte b = 0; b < storage.items.getItemCount(); b++)
                    {
                        var jar = storage.items.getItem(b);
                        if (jar != null && jar.item != null)
                        {
                            ItemManager.dropItem(jar.item, dropPos, false, true, true);
                        }
                    }

                    // Clear items so Unturned's default destruction logic doesn't drop them again at the lower position
                    storage.items.clear();
                }

                // Remove from our storage
                m_Storage.RemoveVault(drop.instanceID);
            }
        }

        public async UniTask UpdateVaultsAsync()
        {
            var config = m_Configuration.Get<RandomVaultsConfiguration>();
            if (config == null) return;

            var activeVaults = m_Storage.GetVaults();
            var validVaultsCount = 0;

            await UniTask.SwitchToMainThread();

            var toRemove = new List<uint>();
            foreach (var vault in activeVaults)
            {
                if (DoesVaultExist(vault))
                {
                    validVaultsCount++;
                }
                else
                {
                    m_Logger.LogInformation($"Vault with InstanceID {vault.InstanceID} at {vault.Position} was destroyed or missing.");
                    toRemove.Add(vault.InstanceID);
                }
            }

            foreach (var id in toRemove)
            {
                m_Storage.RemoveVault(id);
            }

            int toSpawn = config.VaultsCount - validVaultsCount;
            if (toSpawn > 0)
            {
                m_Logger.LogInformation($"Spawning {toSpawn} new vaults...");
                int spawnedCount = 0;
                int totalAttempts = 0;
                int maxTotalAttempts = toSpawn * 10; // Allow more attempts overall

                while (spawnedCount < toSpawn && totalAttempts < maxTotalAttempts)
                {
                    if (await SpawnRandomVaultAsync())
                    {
                        spawnedCount++;
                    }
                    totalAttempts++;
                }

                if (spawnedCount < toSpawn)
                {
                    m_Logger.LogWarning($"Only spawned {spawnedCount}/{toSpawn} vaults after {totalAttempts} total attempts.");
                }
            }

            await m_Storage.SaveAsync();
        }

        private bool DoesVaultExist(VaultInfo vault)
        {
            if (!Regions.tryGetCoordinate(vault.Position, out byte x, out byte y))
                return false;

            if (!BarricadeManager.tryGetRegion(x, y, ushort.MaxValue, out BarricadeRegion region))
                return false;

            return region.drops.Any(d => d.instanceID == vault.InstanceID);
        }

        private async UniTask<bool> SpawnRandomVaultAsync()
        {
            var config = m_Configuration.Get<RandomVaultsConfiguration>();
            if (config == null) return false;

            Vector3? spawnPos = null;

            await UniTask.SwitchToMainThread();

            for (int i = 0; i < config.Spawn.MaxSpawnAttempts; i++)
            {
                float rx = UnityEngine.Random.Range(config.Spawn.MinX, config.Spawn.MaxX);
                float rz = UnityEngine.Random.Range(config.Spawn.MinZ, config.Spawn.MaxZ);
                
                // Start raycast from very high to catch buildings/objects or from RaycastHeight
                Vector3 rayStart = new Vector3(rx, config.Spawn.RaycastHeight, rz);

                // Use a wider mask to include terrain, objects, and buildings
                int mask = RayMasks.BLOCK_BARRICADE | RayMasks.GROUND | RayMasks.ENVIRONMENT;
                
                if (Physics.Raycast(rayStart, Vector3.down, out RaycastHit hit, config.Spawn.RaycastHeight * 1.5f, mask))
                {
                    // Ensure we are not hitting water
                    if (WaterUtility.isPointUnderwater(hit.point))
                        continue;

                    // Normal check to ensure surface is flat enough (0.7f is ~45 degrees)
                    if (hit.normal.y > 0.85f) 
                    {
                        // Add a small offset to prevent clipping into the ground/road
                        // 0.05f to 0.1f is usually enough for Unturned
                        spawnPos = hit.point + new Vector3(0, 0.1f, 0);
                        break;
                    }
                }
            }

            if (spawnPos.HasValue)
            {
                SpawnVaultAt(spawnPos.Value, config);
                return true;
            }
            
            return false;
        }

        private void SpawnVaultAt(Vector3 position, RandomVaultsConfiguration config)
        {
            ItemBarricadeAsset asset = Assets.find(EAssetType.ITEM, config.VaultBarricadeId) as ItemBarricadeAsset;
            if (asset == null)
            {
                m_Logger.LogError($"Could not find barricade asset with ID {config.VaultBarricadeId}");
                return;
            }

            Quaternion rotation = Quaternion.Euler(0, UnityEngine.Random.Range(0, 360), 0);
            
            Transform transform = BarricadeManager.dropBarricade(
                new Barricade(asset),
                null,
                position,
                rotation.eulerAngles.x,
                rotation.eulerAngles.y,
                rotation.eulerAngles.z,
                0,
                0
            );

            if (transform != null)
            {
                var drop = BarricadeManager.FindBarricadeByRootTransform(transform);
                if (drop != null)
                {
                    drop.GetServersideData().barricade.health = (ushort)config.VaultHealth;

                    var interactable = transform.GetComponent<InteractableStorage>();
                    if (interactable != null)
                    {
                        m_LootGenerator.FillVault(interactable);
                    }

                    var vaultInfo = new VaultInfo
                    {
                        InstanceID = drop.instanceID,
                        BarricadeID = config.VaultBarricadeId
                    };
                    vaultInfo.SetPosition(position);
                    vaultInfo.SetRotation(rotation);
                    m_Storage.AddVault(vaultInfo);

                    m_Logger.LogInformation($"Vault spawned at {position} (InstanceID: {drop.instanceID})");
                }
            }
        }

        public void ClearAllVaults()
        {
            UniTask.RunOnThreadPool(async () => 
            {
                await UniTask.SwitchToMainThread();
                var vaults = m_Storage.GetVaults();
                foreach (var vault in vaults)
                {
                    if (Regions.tryGetCoordinate(vault.Position, out byte x, out byte y))
                    {
                        if (BarricadeManager.tryGetRegion(x, y, ushort.MaxValue, out BarricadeRegion region))
                        {
                            var drop = region.drops.FirstOrDefault(d => d.instanceID == vault.InstanceID);
                            if (drop != null)
                            {
                                BarricadeManager.destroyBarricade(drop, x, y, ushort.MaxValue);
                            }
                        }
                    }
                }
                m_Storage.ClearVaults();
                await m_Storage.SaveAsync();
            }).Forget();
        }

        public void RespawnAllVaults()
        {
            ClearAllVaults();
            UpdateVaultsAsync().Forget();
        }

        public bool IsVault(uint instanceID)
        {
            return m_Storage.GetVaults().Any(v => v.InstanceID == instanceID);
        }
    }
}
