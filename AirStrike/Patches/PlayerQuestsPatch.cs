using System;
using HarmonyLib;
using SDG.Unturned;
using UnityEngine;
using Microsoft.Extensions.DependencyInjection;
using AirStrike.API;

namespace AirStrike.Patches
{
    [HarmonyPatch(typeof(PlayerQuests))]
    [HarmonyPatch("ReceiveSetMarkerRequest")]
    public static class PlayerQuestsPatch
    {
        [HarmonyPrefix]
        public static bool Prefix(PlayerQuests __instance, bool newIsMarkerPlaced, Vector3 newMarkerPosition)
        {
            // Only handle if a marker is being placed (left click)
            if (!newIsMarkerPlaced) return true;

            Player player = __instance.player;
            if (player == null) return true;

            var plugin = AirStrikePlugin.Instance;
            if (plugin == null) return true;

            // Check if player is holding binoculars (ID 333 by default)
            var config = plugin.Configuration;
            if (player.equipment.asset != null && player.equipment.asset.id == config.BinocularId)
            {
                // Check if player is zoomed (UseableOptic is zoomed)
                if (player.equipment.useable is UseableOptic)
                {
                    try
                    {
                        var airstrikeService = plugin.ServiceProvider.GetService<IAirstrikeService>();
                        if (airstrikeService != null)
                        {
                            airstrikeService.CallAirstrike(newMarkerPosition, player.channel.owner);
                            
                            // Prevent the actual marker from being set
                            return false; 
                        }
                    }
                    catch (ObjectDisposedException)
                    {
                        // Plugin is likely being reloaded, ignore
                    }
                    catch (Exception)
                    {
                        // Other resolution errors
                    }
                }
            }

            return true;
        }
    }
}
