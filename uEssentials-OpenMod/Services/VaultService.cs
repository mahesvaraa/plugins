using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OpenMod.API.Ioc;
using OpenMod.API.Plugins;
using OpenMod.Core.Helpers;
using OpenMod.Unturned.Players;
using SDG.Unturned;
using Newtonsoft.Json;

namespace UEssentialsOpenMod.Services
{
    [Service]
    public interface IVaultService
    {
        Task<Items?> GetVaultAsync(string playerId);
        Task SaveVaultAsync(string playerId, Items items);
        void SetVaultOpen(string playerId, Items? items);
        bool IsVaultOpen(string playerId);
        Items? GetOpenVault(string playerId);
    }

    [PluginServiceImplementation(Lifetime = ServiceLifetime.Singleton)]
    public class VaultService : IVaultService, IDisposable
    {
        private readonly IOpenModPlugin m_Plugin;
        private readonly ILogger<VaultService> m_Logger;
        private readonly string m_VaultsDirectory;
        private readonly Dictionary<string, Items> m_OpenVaults = new();

        public VaultService(IOpenModPlugin plugin, ILogger<VaultService> logger)
        {
            m_Plugin = plugin;
            m_Logger = logger;
            m_VaultsDirectory = Path.Combine(plugin.WorkingDirectory, "Data", "Vaults");
            
            if (!Directory.Exists(m_VaultsDirectory))
            {
                Directory.CreateDirectory(m_VaultsDirectory);
            }
        }

        public async Task<Items?> GetVaultAsync(string playerId)
        {
            if (m_OpenVaults.TryGetValue(playerId, out var openVault))
            {
                return openVault;
            }

            var filePath = Path.Combine(m_VaultsDirectory, $"{playerId}.json");
            if (!File.Exists(filePath))
            {
                return null;
            }

            try
            {
                var json = await File.ReadAllTextAsync(filePath);
                var data = JsonConvert.DeserializeObject<VaultData>(json);
                if (data == null) return null;

                var items = new Items(PlayerInventory.STORAGE);
                items.resize(data.Width, data.Height);

                foreach (var itemData in data.Items)
                {
                    var item = new Item(itemData.Id, itemData.Amount, itemData.Quality, itemData.State);
                    items.addItem(itemData.X, itemData.Y, itemData.Rot, item);
                }

                return items;
            }
            catch (Exception ex)
            {
                m_Logger.LogError(ex, $"Error loading vault for player {playerId}");
                return null;
            }
        }

        public async Task SaveVaultAsync(string playerId, Items items)
        {
            var data = new VaultData
            {
                Width = items.width,
                Height = items.height,
                Items = new List<VaultItemData>()
            };

            for (byte i = 0; i < items.getItemCount(); i++)
            {
                var jar = items.getItem(i);
                data.Items.Add(new VaultItemData
                {
                    Id = jar.item.id,
                    Amount = jar.item.amount,
                    Quality = jar.item.quality,
                    State = jar.item.state,
                    X = jar.x,
                    Y = jar.y,
                    Rot = jar.rot
                });
            }

            var filePath = Path.Combine(m_VaultsDirectory, $"{playerId}.json");
            try
            {
                var json = JsonConvert.SerializeObject(data, Formatting.Indented);
                await File.WriteAllTextAsync(filePath, json);
            }
            catch (Exception ex)
            {
                m_Logger.LogError(ex, $"Error saving vault for player {playerId}");
            }
        }

        public void SetVaultOpen(string playerId, Items? items)
        {
            if (items != null)
                m_OpenVaults[playerId] = items;
            else
                m_OpenVaults.Remove(playerId);
        }

        public bool IsVaultOpen(string playerId)
        {
            return m_OpenVaults.ContainsKey(playerId);
        }

        public Items? GetOpenVault(string playerId)
        {
            m_OpenVaults.TryGetValue(playerId, out var items);
            return items;
        }

        public void Dispose()
        {
        }
    }

    public class VaultData
    {
        public byte Width { get; set; }
        public byte Height { get; set; }
        public List<VaultItemData> Items { get; set; } = new List<VaultItemData>();
    }

    public class VaultItemData
    {
        public ushort Id { get; set; }
        public byte Amount { get; set; }
        public byte Quality { get; set; }
        public byte[] State { get; set; } = new byte[0];
        public byte X { get; set; }
        public byte Y { get; set; }
        public byte Rot { get; set; }
    }
}
