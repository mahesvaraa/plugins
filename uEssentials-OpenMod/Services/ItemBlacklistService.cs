#nullable enable
using System;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Localization;
using OpenMod.API.Eventing;
using OpenMod.API.Ioc;
using OpenMod.Core.Eventing;
using OpenMod.Unturned.Players.Crafting.Events;
using OpenMod.Unturned.Players.Equipment.Events;
using OpenMod.Unturned.Players.Inventory.Events;
using SDG.Unturned;
using UnityEngine;
using UEssentialsOpenMod.Extensions;

namespace UEssentialsOpenMod.Services
{
    [PluginServiceImplementation(Lifetime = Microsoft.Extensions.DependencyInjection.ServiceLifetime.Singleton)]
    public class ItemBlacklistService : 
        IItemBlacklistService,
        IEventListener<UnturnedPlayerCraftingEvent>,
        IEventListener<UnturnedPlayerItemEquippingEvent>,
        IEventListener<UnturnedPlayerTakingItemEvent>,
        IDisposable
    {
        private readonly IConfiguration m_Configuration;
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;

        public ItemBlacklistService(
            IConfiguration configuration,
            IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer)
        {
            m_Configuration = configuration;
            m_StringLocalizer = stringLocalizer;
            ItemManager.onServerSpawningItemDrop += OnServerSpawningItemDrop;
        }

        public void Dispose()
        {
            ItemManager.onServerSpawningItemDrop -= OnServerSpawningItemDrop;
        }

        private void OnServerSpawningItemDrop(Item item, ref Vector3 location, ref bool shouldAllow)
        {
            if (!shouldAllow) return;

            var config = m_Configuration.Get<UEssentialsConfiguration>();
            if (config != null && config.SpawnItemBlacklist != null && config.SpawnItemBlacklist.Contains(item.id))
            {
                shouldAllow = false;
            }
        }

        public async Task HandleEventAsync(object? sender, UnturnedPlayerCraftingEvent @event)
        {
            var config = m_Configuration.Get<UEssentialsConfiguration>();
            if (config == null || config.CraftItemBlacklist == null || !config.CraftItemBlacklist.Contains(@event.ItemId))
            {
                return;
            }

            if (await @event.Player.HasPermissionAsync("uessentials.bypass.blacklist.craft"))
            {
                return;
            }

            @event.IsCancelled = true;
            var asset = Assets.find(EAssetType.ITEM, @event.ItemId) as ItemAsset;
            string itemName = asset?.itemName ?? @event.ItemId.ToString();
            await @event.Player.PrintHintAsync(m_StringLocalizer["BLACKLISTED_ITEM_CRAFT", itemName, @event.ItemId]);
        }

        public async Task HandleEventAsync(object? sender, UnturnedPlayerItemEquippingEvent @event)
        {
            var config = m_Configuration.Get<UEssentialsConfiguration>();
            ushort itemId = @event.Item.Item.id;
            if (config == null || config.UseItemBlacklist == null || !config.UseItemBlacklist.Contains(itemId))
            {
                return;
            }

            if (await @event.Player.HasPermissionAsync("uessentials.bypass.blacklist.use"))
            {
                return;
            }

            @event.IsCancelled = true;
            var asset = Assets.find(EAssetType.ITEM, itemId) as ItemAsset;
            string itemName = asset?.itemName ?? itemId.ToString();
            await @event.Player.PrintHintAsync(m_StringLocalizer["BLACKLISTED_ITEM_USE", itemName, itemId]);
        }

        public async Task HandleEventAsync(object? sender, UnturnedPlayerTakingItemEvent @event)
        {
            var config = m_Configuration.Get<UEssentialsConfiguration>();
            ushort itemId = @event.ItemData.item.id;
            if (config == null || config.UseItemBlacklist == null || !config.UseItemBlacklist.Contains(itemId))
            {
                return;
            }

            if (await @event.Player.HasPermissionAsync("uessentials.bypass.blacklist.use"))
            {
                return;
            }

            @event.IsCancelled = true;
            var asset = Assets.find(EAssetType.ITEM, itemId) as ItemAsset;
            string itemName = asset?.itemName ?? itemId.ToString();
            await @event.Player.PrintHintAsync(m_StringLocalizer["BLACKLISTED_ITEM_PICKUP", itemName, itemId]);
        }
    }
}
