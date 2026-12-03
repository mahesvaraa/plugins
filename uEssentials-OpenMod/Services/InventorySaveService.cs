using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using OpenMod.API.Ioc;
using OpenMod.API.Plugins;
using OpenMod.API.Prioritization;
using UEssentialsOpenMod.Modules.Kit.Models;

namespace UEssentialsOpenMod.Services
{
    [ServiceImplementation(Priority = Priority.Lowest)]
    public class InventorySaveService : IInventorySaveService
    {
        private readonly string m_DataPath;
        private readonly ILogger<InventorySaveService> m_Logger;
        private Dictionary<string, Dictionary<string, List<AbstractKitItem>>> m_Saves;
        private readonly object m_Lock = new object();

        public InventorySaveService(IPluginAccessor<UEssentialsOpenModPlugin> pluginAccessor, ILogger<InventorySaveService> logger)
        {
            m_Logger = logger;
            m_DataPath = Path.Combine(pluginAccessor.Instance!.WorkingDirectory, "inventory_saves.json");
            m_Saves = new Dictionary<string, Dictionary<string, List<AbstractKitItem>>>();
            LoadSaves();
        }

        private void LoadSaves()
        {
            if (!File.Exists(m_DataPath))
            {
                return;
            }

            try
            {
                string json = File.ReadAllText(m_DataPath);
                var loaded = JsonConvert.DeserializeObject<Dictionary<string, Dictionary<string, List<AbstractKitItem>>>>(json);
                if (loaded != null)
                {
                    m_Saves = loaded;
                }
            }
            catch (Exception ex)
            {
                m_Logger.LogError(ex, "Failed to load inventory saves");
            }
        }

        private async Task SaveToFileAsync()
        {
            try
            {
                string json;
                lock (m_Lock)
                {
                    json = JsonConvert.SerializeObject(m_Saves, Formatting.Indented);
                }
                await File.WriteAllTextAsync(m_DataPath, json);
            }
            catch (Exception ex)
            {
                m_Logger.LogError(ex, "Failed to save inventory saves to file");
            }
        }

        public async Task SaveInventoryAsync(string playerId, string slot, List<AbstractKitItem> items)
        {
            lock (m_Lock)
            {
                if (!m_Saves.ContainsKey(playerId))
                {
                    m_Saves[playerId] = new Dictionary<string, List<AbstractKitItem>>(StringComparer.OrdinalIgnoreCase);
                }
                m_Saves[playerId][slot] = items;
            }
            await SaveToFileAsync();
        }

        public Task<List<AbstractKitItem>?> LoadInventoryAsync(string playerId, string slot)
        {
            lock (m_Lock)
            {
                if (m_Saves.TryGetValue(playerId, out var playerSaves) && playerSaves.TryGetValue(slot, out var items))
                {
                    return Task.FromResult<List<AbstractKitItem>?>(items);
                }
            }
            return Task.FromResult<List<AbstractKitItem>?>(null);
        }

        public Task<List<string>> GetSlotsAsync(string playerId)
        {
            lock (m_Lock)
            {
                if (m_Saves.TryGetValue(playerId, out var playerSaves))
                {
                    return Task.FromResult(new List<string>(playerSaves.Keys));
                }
            }
            return Task.FromResult(new List<string>());
        }
    }
}
