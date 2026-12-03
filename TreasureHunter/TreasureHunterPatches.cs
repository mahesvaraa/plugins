using HarmonyLib;
using SDG.Unturned;
using UnityEngine;
using Microsoft.Extensions.DependencyInjection;
using OpenMod.API.Ioc;
using Microsoft.Extensions.Configuration;
using Autofac;

namespace TreasureHunter
{
    [HarmonyPatch(typeof(UseableMelee))]
    internal static class UseableMeleePatches
    {
        [HarmonyPatch("fire")]
        [HarmonyPostfix]
        public static void PostfixFire(UseableMelee __instance)
        {
            if (!Provider.isServer) return;

            var player = __instance.player;
            if (player == null) return;

            var plugin = TreasureHunterPlugin.Instance;
            if (plugin == null) return;

            var config = plugin.Configuration.Get<TreasureHunterConfiguration>();
            if (config == null) return;

            // Check if player is holding the digging item
            if (player.equipment.asset == null || player.equipment.asset.id != config.DiggingItemId)
            {
                return;
            }

            // Perform raycast to find where the player hit
            float range = ((ItemWeaponAsset)player.equipment.asset).range;
            RaycastInfo raycastInfo = DamageTool.raycast(
                new Ray(player.look.aim.position, player.look.aim.forward), 
                range, 
                RayMasks.DAMAGE_SERVER, 
                player
            );

            // We are interested in hits on the ground or environment
            if (raycastInfo.transform != null)
            {
                var treasureManager = plugin.LifetimeScope.Resolve<ITreasureManager>();
                treasureManager.ProcessHit(player, raycastInfo.point);
            }
        }
    }
}
