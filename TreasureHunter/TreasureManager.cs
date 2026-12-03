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

using Microsoft.Extensions.Localization;
using OpenMod.API.Localization;
using OpenMod.Unturned.Users;
using OpenMod.Core.Console;

namespace TreasureHunter
{
    [Service]
    public interface ITreasureManager
    {
        UniTask InitializeAsync(string workingDirectory);
        void Shutdown();
        UniTask UpdateTreasuresAsync();
        void ClearAllTreasures();
        void ProcessHit(Player player, Vector3 hitPoint);
        IReadOnlyList<TreasurePoint> GetTreasures();
    }

    [PluginServiceImplementation(Lifetime = ServiceLifetime.Singleton)]
    public class TreasureManager : ITreasureManager
    {
        private readonly IConfiguration m_Configuration;
        private readonly ILogger<TreasureManager> m_Logger;
        private readonly ITreasureStorage m_Storage;
        private readonly ITreasureLootGenerator m_LootGenerator;
        private readonly IStringLocalizer m_StringLocalizer;
        private readonly IUnturnedUserDirectory m_UserDirectory;

        public TreasureManager(
            IConfiguration configuration,
            ILogger<TreasureManager> logger,
            ITreasureStorage storage,
            ITreasureLootGenerator lootGenerator,
            IStringLocalizer stringLocalizer,
            IUnturnedUserDirectory userDirectory)
        {
            m_Configuration = configuration;
            m_Logger = logger;
            m_Storage = storage;
            m_LootGenerator = lootGenerator;
            m_StringLocalizer = stringLocalizer;
            m_UserDirectory = userDirectory;
        }

        public async UniTask InitializeAsync(string workingDirectory)
        {
            await m_Storage.LoadAsync(workingDirectory);
            await UpdateTreasuresAsync();
        }

        public void Shutdown()
        {
        }

        public IReadOnlyList<TreasurePoint> GetTreasures()
        {
            return m_Storage.GetTreasures();
        }

        public async UniTask UpdateTreasuresAsync()
        {
            var config = m_Configuration.Get<TreasureHunterConfiguration>();
            if (config == null) return;

            var activeTreasures = m_Storage.GetTreasures();
            int currentCount = activeTreasures.Count;

            int toSpawn = config.TreasureCount - currentCount;
            if (toSpawn > 0)
            {
                m_Logger.LogInformation($"Generating {toSpawn} new treasure points...");
                int spawnedCount = 0;
                for (int i = 0; i < toSpawn; i++)
                {
                    await GenerateRandomTreasureAsync();
                    spawnedCount++;
                }

                if (spawnedCount > 0)
                {
                    await m_Storage.SaveAsync();
                }
            }
        }

        private async UniTask GenerateRandomTreasureAsync()
        {
            var config = m_Configuration.Get<TreasureHunterConfiguration>();
            if (config == null) return;

            await UniTask.SwitchToMainThread();

            for (int i = 0; i < config.Spawn.MaxSpawnAttempts; i++)
            {
                float rx = UnityEngine.Random.Range(config.Spawn.MinX, config.Spawn.MaxX);
                float rz = UnityEngine.Random.Range(config.Spawn.MinZ, config.Spawn.MaxZ);
                Vector3 rayStart = new Vector3(rx, config.Spawn.RaycastHeight, rz);

                int mask = RayMasks.GROUND | RayMasks.ENVIRONMENT;
                
                if (Physics.Raycast(rayStart, Vector3.down, out RaycastHit hit, config.Spawn.RaycastHeight * 1.5f, mask))
                {
                    if (WaterUtility.isPointUnderwater(hit.point))
                        continue;

                    if (hit.normal.y > 0.85f) 
                    {
                        var point = new TreasurePoint();
                        point.SetPosition(hit.point);
                        m_Storage.AddTreasure(point);
                        m_Logger.LogDebug($"Generated treasure point at {hit.point}");
                        return;
                    }
                }
            }
        }

        public void ProcessHit(Player player, Vector3 hitPoint)
        {
            var config = m_Configuration.Get<TreasureHunterConfiguration>();
            if (config == null) return;

            var treasures = m_Storage.GetTreasures();
            bool saved = false;

            UnturnedUser user = m_UserDirectory.GetUser(player);

            foreach (var treasure in treasures)
            {
                float distance = Vector3.Distance(hitPoint, treasure.Position);

                if (distance <= config.DirectDistance)
                {
                    // Direct hit
                    EffectManager.sendEffect(config.DirectHitEffectId, EffectManager.MEDIUM, treasure.Position);
                    treasure.Hits++;
                    
                    if (treasure.Hits >= config.DiggingHitsRequired)
                    {
                        SpawnChestAt(treasure.Position, config);
                        m_Storage.RemoveTreasure(treasure.Id);
                        UpdateTreasuresAsync().Forget();
                        m_Logger.LogInformation($"Player {player.channel.owner.playerID.characterName} dug up a treasure at {treasure.Position}");
                        
                        if (user != null)
                        {
                            _ = user.PrintMessageAsync(m_StringLocalizer["treasure_found"]);
                        }
                    }
                    else
                    {
                        if (user != null)
                        {
                            _ = user.PrintMessageAsync(m_StringLocalizer["digging_progress", treasure.Hits, config.DiggingHitsRequired]);
                        }
                    }
                    saved = true;
                }
                else if (distance <= config.NearDistance)
                {
                    // Near hit
                    EffectManager.sendEffect(config.MinDistanceEffectId, EffectManager.MEDIUM, treasure.Position);
                    
                    if (user != null)
                    {
                        _ = user.PrintMessageAsync(m_StringLocalizer["near_treasure"]);
                    }
                }
            }

            if (saved)
            {
                _ = m_Storage.SaveAsync();
            }
        }

        private void SpawnChestAt(Vector3 position, TreasureHunterConfiguration config)
        {
            ItemBarricadeAsset asset = Assets.find(EAssetType.ITEM, config.ChestBarricadeId) as ItemBarricadeAsset;
            if (asset == null)
            {
                m_Logger.LogError($"Could not find chest asset with ID {config.ChestBarricadeId}");
                return;
            }

            Quaternion rotation = Quaternion.Euler(0, UnityEngine.Random.Range(0, 360), 0);
            
            Transform transform = BarricadeManager.dropBarricade(
                new Barricade(asset),
                null,
                position + new Vector3(0, 0.5f, 0), // Spawn slightly above ground
                rotation.eulerAngles.x,
                rotation.eulerAngles.y,
                rotation.eulerAngles.z,
                0,
                0
            );

            if (transform != null)
            {
                var interactable = transform.GetComponent<InteractableStorage>();
                if (interactable != null)
                {
                    m_LootGenerator.FillChest(interactable);
                }
            }
        }

        public void ClearAllTreasures()
        {
            m_Storage.ClearTreasures();
            _ = m_Storage.SaveAsync();
        }
    }
}
