using HarmonyLib;
using OpenMod.API.Permissions;
using OpenMod.Unturned.Players;
using OpenMod.Unturned.Users;
using SDG.Unturned;
using System.Linq;
using UEssentialsOpenMod.Helpers;
using Microsoft.Extensions.DependencyInjection;
using System;
using UEssentialsOpenMod.Services;

namespace UEssentialsOpenMod.Patches
{
    [HarmonyPatch(typeof(PlayerInventory))]
    public static class InventorySizePatch
    {
        [HarmonyPatch("updateItems")]
        [HarmonyPostfix]
        public static void OnUpdateItemsPostfix(PlayerInventory __instance, byte page, Items newItems)
        {
            ApplyCustomSize(__instance, page);
        }

        private static void ApplyCustomSize(PlayerInventory inventory, byte page)
        {
            if (inventory == null || inventory.player == null || inventory.player.channel == null || inventory.player.channel.owner == null)
            {
                return;
            }

            if (page != 2) // Hands is 2
            {
                return;
            }

            if (inventory.items[page] == null)
            {
                return;
            }

            var serviceProvider = (IServiceProvider)UEssentialsOpenModPlugin.Instance.LifetimeScope;
            var config = serviceProvider.GetRequiredService<UEssentialsConfiguration>();
            if (config == null || !config.InventorySize.Enabled)
            {
                return;
            }

            var steamId = inventory.player.channel.owner.playerID.steamID.ToString();
            var inventoryService = serviceProvider.GetRequiredService<IInventorySizeService>();
            var customSize = inventoryService.GetCustomBackpackSize(steamId);

            if (customSize.HasValue)
            {
                var bestSize = customSize.Value;
                if (inventory.items[page].width < bestSize.width || 
                    inventory.items[page].height < bestSize.height)
                {
                    inventory.items[page].resize(bestSize.width, bestSize.height);
                }
            }
        }

        private static bool CheckPermissionSync(UnturnedPlayer player, string permission)
        {
            return false;
        }
    }
}
