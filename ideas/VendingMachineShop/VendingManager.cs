using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Microsoft.Extensions.Logging;
using SDG.Unturned;
using Steamworks;
using UnityEngine;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace VendingMachineShop
{
    public class VendingSession
    {
        public CSteamID SteamId { get; set; }
        public DateTime OpenedAt { get; set; }
        public Items StorageItems { get; set; }
        public VendingMachineConfig MachineConfig { get; set; }
    }

    public static class VendingManager
    {
        private static readonly ConcurrentDictionary<CSteamID, VendingSession> ActiveSessions = new();

        public static bool IsPlayerInVendingSession(Player player)
        {
            if (player == null || player.channel == null) return false;
            return ActiveSessions.ContainsKey(player.channel.owner.playerID.steamID);
        }

        public static bool TryGetSession(Player player, out VendingSession session)
        {
            session = null;
            if (player == null || player.channel == null) return false;
            return ActiveSessions.TryGetValue(player.channel.owner.playerID.steamID, out session);
        }

        public static void CloseSession(Player player)
        {
            if (player == null || player.channel == null) return;
            ActiveSessions.TryRemove(player.channel.owner.playerID.steamID, out _);
        }

        public static VendingMachineConfig GetMachineByPosition(Vector3 pos)
        {
            var config = VendingMachineShopPlugin.Instance?.PluginConfig;
            if (config?.Machines == null) return null;

            VendingMachineConfig bestMatch = null;
            float bestDistSq = 9f; // В радиусе 3м

            foreach (var machine in config.Machines)
            {
                float distSq = (machine.GetPosition() - pos).sqrMagnitude;
                if (distSq < bestDistSq)
                {
                    bestDistSq = distSq;
                    bestMatch = machine;
                }
            }

            return bestMatch;
        }

        public static VendingMachineConfig GetOrCreateMachine(Vector3 pos)
        {
            var machine = GetMachineByPosition(pos);
            if (machine != null) return machine;

            var config = VendingMachineShopPlugin.Instance?.PluginConfig;

            // Если автомат не найден в конфиге, создаем временную конфигурацию в памяти
            // ВАЖНО: не сохраняем в файл при взаимодействии игрока, чтобы не затирать конфиг
            return new VendingMachineConfig
            {
                Id = "vending_runtime",
                Coords = $"{pos.x.ToString("F1", CultureInfo.InvariantCulture)}, {pos.y.ToString("F1", CultureInfo.InvariantCulture)}, {pos.z.ToString("F1", CultureInfo.InvariantCulture)}",
                StorageWidth = 5,
                StorageHeight = 5,
                Items = CloneTemplateItems(config?.DefaultTemplateItems)
            };
        }

        public static void DiscoverAndRegisterMachines()
        {
            if (LevelObjects.objects == null) return;

            var plugin = VendingMachineShopPlugin.Instance;
            var config = plugin?.PluginConfig;
            if (config == null) return;

            if (!config.Vending.AutoDiscoverMachines)
            {
                return;
            }

            if (config.Machines == null)
            {
                config.Machines = new List<VendingMachineConfig>();
            }

            bool hasNew = false;
            int counter = config.Machines.Count + 1;

            for (byte x = 0; x < Regions.WORLD_SIZE; x++)
            {
                for (byte y = 0; y < Regions.WORLD_SIZE; y++)
                {
                    var regionList = LevelObjects.objects[x, y];
                    if (regionList == null) continue;

                    for (int i = 0; i < regionList.Count; i++)
                    {
                        var obj = regionList[i];
                        if (obj == null || obj.transform == null) continue;

                        if (obj.interactable is InteractableObjectDropper dropper)
                        {
                            Vector3 pos = dropper.transform.position;
                            var existing = GetMachineByPosition(pos);

                            if (existing == null)
                            {
                                string coordsStr = $"{pos.x.ToString("F1", CultureInfo.InvariantCulture)}, {pos.y.ToString("F1", CultureInfo.InvariantCulture)}, {pos.z.ToString("F1", CultureInfo.InvariantCulture)}";
                                var newMachine = new VendingMachineConfig
                                {
                                    Id = $"vending_{counter++}",
                                    Coords = coordsStr,
                                    StorageWidth = 5,
                                    StorageHeight = 5,
                                    Items = CloneTemplateItems(config.DefaultTemplateItems)
                                };

                                config.Machines.Add(newMachine);
                                hasNew = true;
                            }
                        }
                    }
                }
            }

            if (hasNew)
            {
                SaveConfig();
                plugin?.PluginLogger?.LogInformation($"[VendingMachineShop] Discovered new vending machines. Total in config: {config.Machines.Count}");
            }
        }

        public static void SaveConfig()
        {
            try
            {
                var plugin = VendingMachineShopPlugin.Instance;
                if (plugin == null || plugin.PluginConfig == null) return;

                string configPath = Path.Combine(plugin.WorkingDirectory, "config.yaml");

                var serializer = new SerializerBuilder()
                    .WithNamingConvention(CamelCaseNamingConvention.Instance)
                    .Build();

                string yaml = serializer.Serialize(plugin.PluginConfig);
                File.WriteAllText(configPath, yaml);
            }
            catch (Exception ex)
            {
                UnturnedLog.exception(ex, "[VendingMachineShop] Error saving config.yaml:");
            }
        }

        private static List<VendingItemConfig> CloneTemplateItems(List<VendingItemConfig> template)
        {
            var list = new List<VendingItemConfig>();
            if (template == null) return list;

            foreach (var item in template)
            {
                list.Add(new VendingItemConfig
                {
                    ItemId = item.ItemId,
                    Amount = item.Amount,
                    CostExp = item.CostExp
                });
            }

            return list;
        }

        public static void OpenVendingStorage(Player player, VendingMachineConfig machine)
        {
            if (player == null || player.life.isDead || machine == null) return;

            byte width = machine.StorageWidth > 0 ? machine.StorageWidth : (byte)5;
            byte height = machine.StorageHeight > 0 ? machine.StorageHeight : (byte)5;

            var storageItems = new Items(PlayerInventory.STORAGE);
            storageItems.resize(width, height);

            // Автоматическое размещение предметов в хранилище через tryAddItem
            // Игра сама находит свободные ячейки с учетом размера предметов
            if (machine.Items != null)
            {
                foreach (var itemCfg in machine.Items)
                {
                    ItemAsset asset = Assets.find(EAssetType.ITEM, itemCfg.ItemId) as ItemAsset;
                    if (asset == null) continue;

                    Item item = new Item(itemCfg.ItemId, itemCfg.Amount, 100);
                    bool added = storageItems.tryAddItem(item);
                    if (!added)
                    {
                        UnturnedLog.warn($"[VendingMachineShop] Storage in {machine.Id} is full! Could not fit item ID {itemCfg.ItemId}. Consider increasing storageWidth/storageHeight.");
                    }
                }
            }

            var session = new VendingSession
            {
                SteamId = player.channel.owner.playerID.steamID,
                OpenedAt = DateTime.UtcNow,
                StorageItems = storageItems,
                MachineConfig = machine
            };

            ActiveSessions[player.channel.owner.playerID.steamID] = session;

            if (player.inventory.isStoring)
            {
                player.inventory.closeStorage();
            }

            player.inventory.isStoring = true;
            player.inventory.isStorageTrunk = false;
            player.inventory.storage = null;
            player.inventory.updateItems(PlayerInventory.STORAGE, storageItems);
            player.inventory.sendStorage();
        }

        public static VendingItemConfig FindConfigItem(VendingSession session, ushort itemId)
        {
            if (session?.MachineConfig?.Items == null) return null;
            return session.MachineConfig.Items.FirstOrDefault(i => i.ItemId == itemId);
        }

        public static void RestockItem(Player player, ushort itemId, byte x, byte y, byte rot)
        {
            if (player == null || !TryGetSession(player, out var session)) return;

            var itemCfg = FindConfigItem(session, itemId);
            byte amount = itemCfg?.Amount ?? 1;

            // Восполняем предмет в освободившуюся ячейку
            Item restoredItem = new Item(itemId, amount, 100);
            player.inventory.items[PlayerInventory.STORAGE].addItem(x, y, rot, restoredItem);
        }
    }
}
