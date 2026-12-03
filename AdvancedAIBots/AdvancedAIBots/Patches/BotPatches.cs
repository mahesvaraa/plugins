using System;
using System.Reflection;
using HarmonyLib;
using SDG.Unturned;
using Steamworks;
using UnityEngine;
using AdvancedAIBots.Components;
using AdvancedAIBots.Services;

namespace AdvancedAIBots.Patches
{
    [HarmonyPatch]
    public static class BotPatches
    {
        private static IAIBotManager? GetBotManager()
        {
            // We can't easily get it via DI here without a static reference or similar
            // But we can check for AIBotComponent on the player
            return null;
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(SleekPlayer), MethodType.Constructor, new Type[] { typeof(SteamPlayer), typeof(bool), typeof(SleekPlayer.ESleekPlayerDisplayContext) })]
        public static void SleekPlayerConstructorPostfix(SleekPlayer __instance, SteamPlayer newPlayer)
        {
            if (newPlayer?.player != null && newPlayer.player.GetComponent<AIBotComponent>() != null)
            {
                __instance.IsVisible = false;
            }
        }

        // Разрешаем зомби реагировать на ботов
        [HarmonyPrefix]
        [HarmonyPatch(typeof(Zombie), "alert")]
        [HarmonyPatch(new Type[] { typeof(Player) })]
        public static bool ZombieAlertPrefix(Player newPlayer)
        {
            if (newPlayer == null) return true;
            
            // Убрали игнорирование ботов, теперь зомби будут агриться на ботов
            return true;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(PlayerDashboardInformationUI), "SortAndRebuildPlayers")]
        public static bool SortAndRebuildPlayersPrefix()
        {
            try
            {
                var sortedClientsField = typeof(PlayerDashboardInformationUI).GetField("sortedClients", BindingFlags.Static | BindingFlags.NonPublic);
                var playersListField = typeof(PlayerDashboardInformationUI).GetField("playersList", BindingFlags.Static | BindingFlags.NonPublic);
                var playerSortButtonField = typeof(PlayerDashboardInformationUI).GetField("playerSortButton", BindingFlags.Static | BindingFlags.NonPublic);

                if (sortedClientsField == null || playersListField == null || playerSortButtonField == null) return true;

                var sortedClients = (System.Collections.Generic.List<SteamPlayer>)sortedClientsField.GetValue(null);
                var playersList = playersListField.GetValue(null);
                var playerSortButton = (SleekButtonState)playerSortButtonField.GetValue(null);

                sortedClients.Clear();
                foreach (var client in Provider.clients)
                {
                    if (client?.player != null && client.player.GetComponent<AIBotComponent>() == null)
                    {
                        sortedClients.Add(client);
                    }
                }

                if (!Provider.modeConfigData.Gameplay.Group_Player_List || playerSortButton.state == 0)
                {
                    var onCreatePlayerEntryMethod = typeof(PlayerDashboardInformationUI).GetMethod("OnCreatePlayerEntry", BindingFlags.Static | BindingFlags.NonPublic);
                    var delegateType = playersList.GetType().GetField("onCreateElement").FieldType;
                    playersList.GetType().GetField("onCreateElement").SetValue(playersList, Delegate.CreateDelegate(delegateType, onCreatePlayerEntryMethod));
                    sortedClients.Sort((SteamPlayer lhs, SteamPlayer rhs) => lhs.GetLocalDisplayName().CompareTo(rhs.GetLocalDisplayName()));
                }
                else
                {
                    var onCreatePlayerEntryWithGroupingMethod = typeof(PlayerDashboardInformationUI).GetMethod("OnCreatePlayerEntryWithGrouping", BindingFlags.Static | BindingFlags.NonPublic);
                    var delegateType = playersList.GetType().GetField("onCreateElement").FieldType;
                    playersList.GetType().GetField("onCreateElement").SetValue(playersList, Delegate.CreateDelegate(delegateType, onCreatePlayerEntryWithGroupingMethod));
                    sortedClients.Sort(delegate (SteamPlayer lhs, SteamPlayer rhs)
                    {
                        int num = lhs.player.quests.groupID.CompareTo(rhs.player.quests.groupID);
                        return (num != 0) ? num : lhs.GetLocalDisplayName().CompareTo(rhs.GetLocalDisplayName());
                    });
                }

                playersList.GetType().GetMethod("ForceRebuildElements").Invoke(playersList, null);
                return false; // Skip original
            }
            catch
            {
                return true;
            }
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(CommandPlayers), "execute")]
        public static bool CommandPlayersPrefix(CSteamID executorID, string parameter, CommandPlayers __instance)
        {
            try
            {
                if (Provider.clients == null) return true;

                var localizationField = typeof(Command).GetField("localization", BindingFlags.Instance | BindingFlags.NonPublic);
                var localization = localizationField?.GetValue(__instance) as Local;

                int count = 0;
                foreach (var c in Provider.clients)
                {
                    if (c?.player != null && c.player.GetComponent<AIBotComponent>() == null)
                        count++;
                }

                string totalText = localization != null ? localization.format("Players_Total", count) : $"Total players: {count}";
                if (executorID == CSteamID.Nil)
                {
                    CommandWindow.Log(totalText);
                }
                else
                {
                    ChatManager.say(executorID, totalText, Color.white);
                }

                foreach (SteamPlayer steamPlayer in Provider.clients)
                {
                    if (steamPlayer?.player == null || steamPlayer.player.GetComponent<AIBotComponent>() != null) continue;
                    
                    string text = localization != null 
                        ? localization.format("PlayerIDText", steamPlayer.playerID.steamID, steamPlayer.playerID.playerName, steamPlayer.playerID.characterName, (int)(steamPlayer.ping * 1000f)) 
                        : $"[{steamPlayer.playerID.steamID}] {steamPlayer.playerID.playerName} ({steamPlayer.playerID.characterName}) - Ping: {(int)(steamPlayer.ping * 1000f)}";

                    if (executorID == CSteamID.Nil)
                    {
                        CommandWindow.Log(text);
                    }
                    else
                    {
                        ChatManager.say(executorID, text, Color.white);
                    }
                }
                return false;
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogError($"[AdvancedAIBots] Exception in CommandPlayers patch: {ex}");
                return true;
            }
        }

        /// <summary>
        /// Intercept player data registration in SteamGameServer to exclude bots from A2S_INFO / Steam Player Count.
        /// </summary>
        [HarmonyPrefix]
        [HarmonyPatch(typeof(SteamGameServer), nameof(SteamGameServer.BUpdateUserData))]
        public static bool SteamGameServer_BUpdateUserData_Prefix(CSteamID steamIDUser)
        {
            try
            {
                if (Provider.clients != null)
                {
                    foreach (var client in Provider.clients)
                    {
                        if (client != null && client.playerID.steamID == steamIDUser)
                        {
                            if (client.player != null && client.player.GetComponent<AIBotComponent>() != null)
                            {
                                return false;
                            }
                            break;
                        }
                    }
                }
            }
            catch
            {
                // ignore
            }
            return true;
        }

        /// <summary>
        /// Reset bot player count after server info update so bots do not inflate online counts.
        /// </summary>
        [HarmonyPostfix]
        [HarmonyPatch(typeof(Provider), "updateServerInfo")]
        public static void Provider_UpdateServerInfo_Postfix()
        {
            SteamGameServer.SetBotPlayerCount(0);
        }
    }
}
