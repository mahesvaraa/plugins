using HarmonyLib;
using SDG.Unturned;
using UEssentialsOpenMod.Components;
using UnityEngine;
using Microsoft.Extensions.Configuration;

namespace UEssentialsOpenMod.Patches
{
    [HarmonyPatch]
    public static class GradualRecoveryPatches
    {
        public static bool IsProcessing = false;
        public static Player? CurrentTarget = null;

        private static UEssentialsConfiguration? GetConfig()
        {
            return UEssentialsOpenModPlugin.Instance?.Configuration?.Get<UEssentialsConfiguration>();
        }

        [HarmonyPatch(typeof(UseableConsumeable), "performUseOnSelf")]
        [HarmonyPrefix]
        public static void PerformUseOnSelfPrefix(UseableConsumeable __instance, ItemConsumeableAsset asset)
        {
            var config = GetConfig();
            if (config == null || !config.GradualRecovery.Enabled) return;

            IsProcessing = true;
            CurrentTarget = __instance.player;
        }

        [HarmonyPatch(typeof(UseableConsumeable), "performUseOnSelf")]
        [HarmonyPostfix]
        public static void PerformUseOnSelfPostfix()
        {
            IsProcessing = false;
            CurrentTarget = null;
        }

        [HarmonyPatch(typeof(UseableConsumeable), "performAid")]
        [HarmonyPrefix]
        public static void PerformAidPrefix(UseableConsumeable __instance, ItemConsumeableAsset asset)
        {
            var config = GetConfig();
            if (config == null || !config.GradualRecovery.Enabled) return;

            IsProcessing = true;
            // enemy is a private field in UseableConsumeable
            var enemyField = typeof(UseableConsumeable).GetField("enemy", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            CurrentTarget = enemyField?.GetValue(__instance) as Player;
        }

        [HarmonyPatch(typeof(UseableConsumeable), "performAid")]
        [HarmonyPostfix]
        public static void PerformAidPostfix()
        {
            IsProcessing = false;
            CurrentTarget = null;
        }

        [HarmonyPatch(typeof(PlayerLife), nameof(PlayerLife.askHeal))]
        [HarmonyPrefix]
        public static bool AskHealPrefix(PlayerLife __instance, byte amount)
        {
            if (IsProcessing && CurrentTarget == __instance.player)
            {
                var config = GetConfig();
                if (config != null && config.GradualRecovery.Enabled)
                {
                    var comp = __instance.player.gameObject.GetOrAddComponent<GradualRecoveryComponent>();
                    comp.Initialize(__instance.player);
                    comp.AddHealth(amount, config.GradualRecovery.HealthPercentPerSecond);
                    return false;
                }
            }
            return true;
        }

        [HarmonyPatch(typeof(PlayerLife), nameof(PlayerLife.askEat))]
        [HarmonyPrefix]
        public static bool AskEatPrefix(PlayerLife __instance, byte amount)
        {
            if (IsProcessing && CurrentTarget == __instance.player)
            {
                var config = GetConfig();
                if (config != null && config.GradualRecovery.Enabled)
                {
                    var comp = __instance.player.gameObject.GetOrAddComponent<GradualRecoveryComponent>();
                    comp.Initialize(__instance.player);
                    comp.AddFood(amount, config.GradualRecovery.FoodPercentPerSecond);
                    return false;
                }
            }
            return true;
        }

        [HarmonyPatch(typeof(PlayerLife), nameof(PlayerLife.askDrink))]
        [HarmonyPrefix]
        public static bool AskDrinkPrefix(PlayerLife __instance, byte amount)
        {
            if (IsProcessing && CurrentTarget == __instance.player)
            {
                var config = GetConfig();
                if (config != null && config.GradualRecovery.Enabled)
                {
                    var comp = __instance.player.gameObject.GetOrAddComponent<GradualRecoveryComponent>();
                    comp.Initialize(__instance.player);
                    comp.AddWater(amount, config.GradualRecovery.WaterPercentPerSecond);
                    return false;
                }
            }
            return true;
        }

        [HarmonyPatch(typeof(PlayerLife), nameof(PlayerLife.askDisinfect))]
        [HarmonyPrefix]
        public static bool AskDisinfectPrefix(PlayerLife __instance, byte amount)
        {
            if (IsProcessing && CurrentTarget == __instance.player)
            {
                var config = GetConfig();
                if (config != null && config.GradualRecovery.Enabled)
                {
                    var comp = __instance.player.gameObject.GetOrAddComponent<GradualRecoveryComponent>();
                    comp.Initialize(__instance.player);
                    comp.AddVirus(amount, config.GradualRecovery.VirusPercentPerSecond);
                    return false;
                }
            }
            return true;
        }
    }
}
