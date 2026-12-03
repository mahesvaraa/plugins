using System;
using System.Collections.Generic;
using SDG.Unturned;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OpenMod.API.Ioc;
using OpenMod.API.Plugins;

namespace RandomVaults
{
    [Service]
    public interface ILootGenerator
    {
        void FillVault(InteractableStorage storage);
    }

    [PluginServiceImplementation(Lifetime = ServiceLifetime.Singleton)]
    public class LootGenerator : ILootGenerator
    {
        private readonly IConfiguration m_Configuration;
        private readonly ILogger<LootGenerator> m_Logger;
        private readonly Random m_Random;

        public LootGenerator(IConfiguration configuration, ILogger<LootGenerator> logger)
        {
            m_Configuration = configuration;
            m_Logger = logger;
            m_Random = new Random();
        }

        public void FillVault(InteractableStorage storage)
        {
            if (storage == null || storage.items == null) return;

            var config = m_Configuration.Get<RandomVaultsConfiguration>();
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
                        m_Logger.LogDebug($"Could not add item {lootItem.ItemId} to vault at {storage.transform.position} - storage full.");
                        break;
                    }
                }
            }
        }
    }
}
