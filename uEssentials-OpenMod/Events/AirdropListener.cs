#nullable enable
using System;
using System.Linq;
using System.Threading.Tasks;
using OpenMod.API.Eventing;
using OpenMod.Unturned.Building.Events;
using SDG.Unturned;
using UnityEngine;
using Microsoft.Extensions.Configuration;

namespace UEssentialsOpenMod.Events
{
    public class AirdropListener : IEventListener<UnturnedBarricadeDeployedEvent>
    {
        private readonly IConfiguration m_Configuration;

        public AirdropListener(IConfiguration configuration)
        {
            m_Configuration = configuration;
        }

        public Task HandleEventAsync(object? sender, UnturnedBarricadeDeployedEvent @event)
        {
            var config = m_Configuration.Get<UEssentialsConfiguration>();
            if (config == null)
            {
                return Task.CompletedTask;
            }

            // Check if it's the airdrop barricade (Carepackage)
            // Default carepackage ID is 1374
            if (@event.Buildable.BarricadeDrop.asset.id != 1374)
            {
                return Task.CompletedTask;
            }

            // Custom Loot Logic
            if (config.Airdrop.UseCustomLoot)
            {
                if (@event.Buildable.BarricadeDrop.interactable is InteractableStorage storage)
                {
                    // Clear existing items
                    storage.items.clear();

                    // Add custom items from config
                    var random = new System.Random();
                    foreach (var lootItem in config.Airdrop.CustomLoot)
                    {
                        if (random.NextDouble() * 100 <= lootItem.Chance)
                        {
                            for (int i = 0; i < lootItem.Amount; i++)
                            {
                                var item = new Item(lootItem.ItemId, true);
                                if (!storage.items.tryAddItem(item))
                                {
                                    // Storage full
                                    break;
                                }
                            }
                        }
                    }
                    storage.rebuildState();
                }
            }

            // Landmine Logic
            if (config.Airdrop.EnableLandmines)
            {
                SpawnLandmines(config, @event.Buildable.BarricadeDrop.model.position);
            }

            return Task.CompletedTask;
        }

        private void SpawnLandmines(UEssentialsConfiguration config, Vector3 center)
        {
            int count = config.Airdrop.LandmineCount;
            float radius = config.Airdrop.LandmineRadius;
            ushort landmineId = config.Airdrop.LandmineID;

            for (int i = 0; i < count; i++)
            {
                // Random position in circle
                Vector2 randomCircle = UnityEngine.Random.insideUnitCircle * radius;
                Vector3 spawnPos = center + new Vector3(randomCircle.x, 0, randomCircle.y);

                // Raycast to find ground
                // Start from high up relative to the drop or just use the drop height + some offset?
                // Airdrops land on ground, so center.y is ground height.
                // We raycast from center.y + 2 down to find the ground.
                
                if (Physics.Raycast(spawnPos + Vector3.up * 2f, Vector3.down, out RaycastHit hit, 10f, RayMasks.BLOCK_COLLISION))
                {
                    spawnPos = hit.point;
                }
                
                try
                {
                    // Spawn landmine
                    // We need to create a barricade instance
                    var barricade = new Barricade(landmineId);
                    
                    // dropBarricade(Barricade newBarricade, Transform newHit, Vector3 newPoint, float newAngle_X, float newAngle_Y, float newAngle_Z, ulong newOwner, ulong newGroup)
                    BarricadeManager.dropBarricade(barricade, null, spawnPos, 0, 0, 0, 0, 0);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[UEssentials] Failed to spawn landmine: {ex.Message}");
                }
            }
        }
    }
}
