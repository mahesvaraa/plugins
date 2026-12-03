using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using SDG.Unturned;
using Steamworks;
using UnityEngine;
using DynamicNPC.Components;

namespace DynamicNPC.Patches
{
    /// <summary>
    /// Патч для игнорирования NPC зомби.
    /// </summary>
    [HarmonyPatch(typeof(Zombie), "alert")]
    [HarmonyPatch(new Type[] { typeof(Player) })]
    public static class ZombieAlertPatch
    {
        [HarmonyPrefix]
        public static bool Prefix(Player newPlayer)
        {
            try
            {
                if (newPlayer == null) return true;
                
                var ignoreComponent = newPlayer.GetComponent<ZombieIgnoreComponent>();
                if (ignoreComponent != null && ignoreComponent.IgnoreZombies)
                {
                    return false; // Отменяем агр зомби
                }
                return true;
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogError($"[DynamicNPC] Exception in ZombieAlertPatch: {ex}");
                return true;
            }
        }
    }

    /// <summary>
    /// Патч для отключения эффекта крови у NPC.
    /// </summary>
    [HarmonyPatch(typeof(DamageTool))]
    public static class DamageToolBloodPatch
    {
        [HarmonyPrefix]
        [HarmonyPatch("ServerSpawnBulletImpact")]
        public static bool ServerSpawnBulletImpactPrefix(Transform colliderTransform)
        {
            return CheckDisableBlood(colliderTransform);
        }

        [HarmonyPrefix]
        [HarmonyPatch("ServerSpawnLegacyImpact")]
        public static bool ServerSpawnLegacyImpactPrefix(Transform colliderTransform)
        {
            return CheckDisableBlood(colliderTransform);
        }

        private static bool CheckDisableBlood(Transform colliderTransform)
        {
            try
            {
                if (colliderTransform == null) return true;
                
                var player = colliderTransform.GetComponentInParent<Player>();
                if (player != null && player.channel != null && player.channel.owner != null && NpcRegistry.IsNpc(player.channel.owner.playerID.steamID))
                {
                    if (NpcRegistry.NpcDisableBlood.Contains(player.channel.owner.playerID.steamID))
                    {
                        return false; // Отменяем эффект крови
                    }
                }
                return true;
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogError($"[DynamicNPC] Exception in DamageToolBloodPatch: {ex}");
                return true;
            }
        }
    }

    /// <summary>
    /// Патч для команды /players, чтобы NPC не отображались в списке игроков в консоли или чате.
    /// </summary>
    [HarmonyPatch(typeof(CommandPlayers), "execute")]
    public static class CommandPlayersPatch
    { 
        [HarmonyPrefix]
        public static bool Prefix(CSteamID executorID, string parameter, CommandPlayers __instance)
        { 
            try
            {
                if (Provider.clients == null) return true;

                // Получаем локализацию через рефлексию
                var localizationField = typeof(Command).GetField("localization", BindingFlags.Instance | BindingFlags.NonPublic);
                var localization = localizationField?.GetValue(__instance) as Local;

                // Если вызвано из консоли или игроком
                int count = 0;
                foreach (var c in Provider.clients)
                {
                    if (c?.playerID != null && !NpcRegistry.IsNpc(c.playerID.steamID))
                        count++;
                }

                if (executorID == CSteamID.Nil)
                {
                    CommandWindow.Log(localization != null ? localization.format("Players_Total", count) : $"Total players: {count}");
                }
                else
                {
                    ChatManager.say(executorID, localization != null ? localization.format("Players_Total", count) : $"Total players: {count}", Color.white);
                }

                foreach (SteamPlayer steamPlayer in Provider.clients)
                {
                    if (steamPlayer?.playerID == null || NpcRegistry.IsNpc(steamPlayer.playerID.steamID)) continue;
                    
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
                UnityEngine.Debug.LogError($"[DynamicNPC] Exception in CommandPlayers patch: {ex}");
                return true;
            }
        }
    }

    /// <summary>
    /// Патч для применения кастомного цвета ника в списке игроков (Tab).
    /// </summary>
    [HarmonyPatch(typeof(SleekPlayer), MethodType.Constructor, new Type[] { typeof(SteamPlayer), typeof(bool), typeof(SleekPlayer.ESleekPlayerDisplayContext) })]
    public static class SleekPlayerConstructorPatch
    {
        [HarmonyPostfix]
        public static void Postfix(SleekPlayer __instance, object[] __args)
        {
            try
            {
                if (__args == null || __args.Length == 0) return;
                
                SteamPlayer player = __args[0] as SteamPlayer;
                if (player == null || player.playerID == null) return;

                if (NpcRegistry.IsNpc(player.playerID.steamID))
                {
                    // Проверяем, есть ли кастомный цвет для этого NPC
                    if (NpcRegistry.NpcNameColors.TryGetValue(player.playerID.steamID, out Color customColor))
                    {
                        // В SleekPlayer есть поле nameLabel (тип ISleekLabel)
                        var nameLabelField = typeof(SleekPlayer).GetField("nameLabel", BindingFlags.Instance | BindingFlags.NonPublic);
                        if (nameLabelField != null)
                        {
                            var nameLabel = nameLabelField.GetValue(__instance) as ISleekLabel;
                            if (nameLabel != null)
                            {
                                nameLabel.TextColor = customColor;
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogError($"[DynamicNPC] Exception in SleekPlayerConstructorPatch: {ex}");
            }
        }
    }
}
