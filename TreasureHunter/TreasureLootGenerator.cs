using System;
using System.Collections.Generic;
using SDG.Unturned;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OpenMod.API.Ioc;

namespace TreasureHunter
{
    [Service]
    public interface ITreasureLootGenerator
    {
        void FillChest(InteractableStorage storage);
    }

    [PluginServiceImplementation(Lifetime = ServiceLifetime.Singleton)]
    public class TreasureLootGenerator : ITreasureLootGenerator
    {
        private readonly IConfiguration m_Configuration;
        private readonly ILogger<TreasureLootGenerator> m_Logger;
        private readonly Random m_Random;

        public TreasureLootGenerator(IConfiguration configuration, ILogger<TreasureLootGenerator> logger)
        {
            m_Configuration = configuration;
            m_Logger = logger;
            m_Random = new Random();
        }

        public void FillChest(InteractableStorage storage)
        {
            if (storage == null || storage.items == null) return;

            var config = m_Configuration.Get<TreasureHunterConfiguration>();
            if (config?.LootTable == null) return;

            storage.items.clear();

            foreach (var lootItem in config.LootTable)
            {
                if (m_Random.NextDouble() > lootItem.Chance) continue;

                int amount = m_Random.Next(lootItem.MinAmount, lootItem.MaxAmount + 1);
                for (int i = 0; i < amount; i++)
                {
                    Item item = new Item(lootItem.ItemId, true);
                    if (!storage.items.tryAddItem(item))
                    {
                        m_Logger.LogDebug($"Could not add item {lootItem.ItemId} to chest at {storage.transform.position} - storage full.");
                        break;
                    }
                }
            }
        }
    }
}
