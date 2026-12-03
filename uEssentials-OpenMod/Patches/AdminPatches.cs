#nullable enable
using HarmonyLib;
using OpenMod.API.Permissions;
using OpenMod.Unturned.Users;
using SDG.Unturned;
using SDG.NetPak;
using SDG.NetTransport;
using Steamworks;
using UnityEngine;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using UEssentialsOpenMod.Configuration;
using System.Collections.Generic;
using System.Linq;

namespace UEssentialsOpenMod.Patches
{
    [HarmonyPatch]
    internal static class AdminPatches
    {
        private static UEssentialsConfiguration? GetConfig()
        {
            var instance = UEssentialsOpenModPlugin.Instance;
            if (instance == null || instance.Configuration == null)
            {
                return null;
            }

            return instance.Configuration.Get<UEssentialsConfiguration>();
        }

        private static bool IsRealPlayer(Player? player)
        {
            if (player == null || player.channel == null || player.channel.owner == null) return false;

            // Ignore NPCs from DynamicNPC or other plugins that use custom transport connections
            var transport = player.channel.owner.transportConnection;
            if (transport == null) return false;

            string transportName = transport.GetType().Name;
            if (transportName.Contains("NPC") || transportName.Contains("Loopback"))
            {
                return false;
            }

            // Also check SteamID (NPCs usually have fake SteamIDs)
            if (player.channel.owner.playerID.steamID.m_SteamID > 0x7FFFFFFFFFFFFFFF) // Example check for very large IDs
            {
                // This is a bit risky, let's stick to transport check and common NPC patterns
            }

            return true;
        }

        private static bool HasAccessPermission(Player? player)
        {
            if (!IsRealPlayer(player)) return false;

            var config = GetConfig();
            if (config == null || !config.Admin.OverrideAccess) return false;
            
            if (player!.channel.owner.isAdmin) return true;

            return false;
        }

        private static bool HasVisionPermission(Player? player)
        {
            if (!IsRealPlayer(player)) return false;

            var config = GetConfig();
            if (config == null || !config.Admin.Vision) return false;

            if (player!.channel.owner.isAdmin) return true;

            return false;
        }

        [HarmonyPatch(typeof(InteractableDoor), nameof(InteractableDoor.checkToggle))]
        [HarmonyPrefix]
        public static bool DoorCheckTogglePrefix(InteractableDoor __instance, CSteamID enemyPlayer, CSteamID enemyGroup, ref bool __result)
        {
            var player = PlayerTool.getPlayer(enemyPlayer);
            if (player != null && HasAccessPermission(player))
            {
                __result = true;
                return false;
            }
            return true;
        }

        [HarmonyPatch(typeof(ObjectManager), "ReceiveToggleObjectBinaryStateRequest")]
        [HarmonyPrefix]
        public static bool ReceiveToggleObjectBinaryStateRequestPrefix(in ServerInvocationContext context, byte x, byte y, ushort index, bool isUsed)
        {
            var player = context.GetPlayer();
            if (player != null && HasAccessPermission(player))
            {
                // We bypass the conditions check and grant access
                if (Regions.checkSafe(x, y) && index < LevelObjects.objects[x, y].Count && LevelObjects.objects[x, y][index] != null)
                {
                    var levelObject = LevelObjects.objects[x, y][index];
                    var interactable = levelObject.interactable as InteractableObjectBinaryState;
                    if (interactable != null && interactable.isUsed != isUsed)
                    {
                        // Use reflection to call the internal method
                        var sendMethod = typeof(ObjectManager).GetField("SendObjectBinaryState", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
                        if (sendMethod != null)
                        {
                            var method = sendMethod.GetValue(null);
                            if (method != null)
                            {
                                var invokeMethod = method.GetType().GetMethods()
                                    .FirstOrDefault(m => m.Name == "InvokeAndLoopback" && m.GetParameters().Length == 6 && m.GetParameters()[1].ParameterType == typeof(List<ITransportConnection>));
                                if (invokeMethod != null)
                                {
                                    invokeMethod.Invoke(method, new object[] { 
                                        ENetReliability.Reliable, 
                                        ObjectManager.GatherRemoteClientConnections(x, y), 
                                        x, y, index, isUsed 
                                    });
                                    
                                    levelObject.state[0] = (byte)(isUsed ? 1 : 0);
                                    return false; // Skip original
                                }
                            }
                        }
                    }
                }
            }
            return true;
        }

        [HarmonyPatch(typeof(PlayerQuests), nameof(PlayerQuests.isMemberOfSameGroupAs))]
        [HarmonyPrefix]
        public static bool IsMemberOfSameGroupAsPrefix(PlayerQuests __instance, Player player, ref bool __result)
        {
            // If the player doing the check (__instance.player) is an admin with vision,
            // they see the 'player' as a group member.
            // This enables map markers and player list names.
            
            // SECURITY: Never apply this if the 'player' being checked is an NPC.
            // This prevents client-side kicks when the game tries to sync group data for fake players.
            if (!IsRealPlayer(player))
            {
                return true;
            }

            if (HasVisionPermission(__instance.player))
            {
                __result = true;
                return false;
            }
            return true;
        }

        [HarmonyPatch(typeof(InteractableStorage), nameof(InteractableStorage.checkStore))]
        [HarmonyPrefix]
        public static bool StorageCheckStorePrefix(InteractableStorage __instance, CSteamID enemyPlayer, CSteamID enemyGroup, ref bool __result)
        {
            var player = PlayerTool.getPlayer(enemyPlayer);
            if (player != null && HasAccessPermission(player))
            {
                __result = true;
                return false;
            }
            return true;
        }

        [HarmonyPatch(typeof(OwnershipTool), nameof(OwnershipTool.checkToggle), typeof(CSteamID), typeof(ulong), typeof(CSteamID), typeof(ulong))]
        [HarmonyPrefix]
        public static bool OwnershipCheckTogglePrefix(CSteamID player_0, ulong player_1, CSteamID group_0, ulong group_1, ref bool __result)
        {
            var player = PlayerTool.getPlayer(player_0);
            if (player != null && HasAccessPermission(player))
            {
                __result = true;
                return false;
            }
            return true;
        }
    }
}
