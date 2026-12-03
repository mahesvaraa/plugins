using HarmonyLib;
using SDG.Unturned;
using UEssentialsOpenMod.Services;
using UEssentialsOpenMod.Helpers;
using UEssentialsOpenMod.API;

namespace UEssentialsOpenMod.Patches
{
    [HarmonyPatch(typeof(PlayerLife))]
    internal static class GodModeStatusPatch
    {
        private static bool IsGodMode(PlayerLife instance)
        {
            var godVanishService = Service.GetService<IGodVanishService>();
            if (godVanishService == null) return false;

            return godVanishService.IsGodModeEnabled(instance.channel.owner.playerID.steamID.m_SteamID.ToString());
        }

        private static bool IsInfiniteStamina(PlayerLife instance)
        {
            var godVanishService = Service.GetService<IGodVanishService>();
            if (godVanishService == null) return false;

            return godVanishService.IsInfiniteStaminaEnabled(instance.channel.owner.playerID.steamID.m_SteamID.ToString());
        }

        [HarmonyPrefix]
        [HarmonyPatch(nameof(PlayerLife.askStarve))]
        private static bool PrefixAskStarve(PlayerLife __instance)
        {
            return !IsGodMode(__instance);
        }

        [HarmonyPrefix]
        [HarmonyPatch(nameof(PlayerLife.askDehydrate))]
        private static bool PrefixAskDehydrate(PlayerLife __instance)
        {
            return !IsGodMode(__instance);
        }

        [HarmonyPrefix]
        [HarmonyPatch(nameof(PlayerLife.askInfect))]
        private static bool PrefixAskInfect(PlayerLife __instance)
        {
            return !IsGodMode(__instance);
        }

        [HarmonyPrefix]
        [HarmonyPatch(nameof(PlayerLife.serverSetBleeding))]
        private static bool PrefixServerSetBleeding(PlayerLife __instance, bool newBleeding)
        {
            // Only cancel if trying to set bleeding to true
            if (!newBleeding) return true;
            return !IsGodMode(__instance);
        }

        [HarmonyPrefix]
        [HarmonyPatch(nameof(PlayerLife.serverSetLegsBroken))]
        private static bool PrefixServerSetLegsBroken(PlayerLife __instance, bool newLegsBroken)
        {
            // Only cancel if trying to set legs broken to true
            if (!newLegsBroken) return true;
            return !IsGodMode(__instance);
        }

        [HarmonyPrefix]
        [HarmonyPatch(nameof(PlayerLife.askTire))]
        private static bool PrefixAskTire(PlayerLife __instance)
        {
            return !IsInfiniteStamina(__instance);
        }

        [HarmonyPrefix]
        [HarmonyPatch("doDamage")]
        private static bool PrefixDoDamage(PlayerLife __instance, ref EPlayerKill kill)
        {
            if (IsGodMode(__instance))
            {
                kill = EPlayerKill.NONE;
                return false;
            }
            return true;
        }
    }
}
