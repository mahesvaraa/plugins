using HarmonyLib;
using SDG.Unturned;
using ArmorPlates;

namespace ArmorPlates.Patches
{
    [HarmonyPatch(typeof(PlayerLife))]
    internal static class PlayerLifePatches
    {
        [HarmonyPrefix]
        [HarmonyPatch(nameof(PlayerLife.askTire))]
        public static bool AskTirePrefix(PlayerLife __instance, byte amount)
        {
            // If infinite stamina is enabled, we prevent stamina loss.
            // However, we might want to allow it if we are using stamina bar for armor.
            // Wait, if we use stamina bar for armor, we don't want Unturned to decrease it.
            // So we always return false here if our plugin is active.
            return false; 
        }

        [HarmonyPrefix]
        [HarmonyPatch(nameof(PlayerLife.askRest))]
        public static bool AskRestPrefix(PlayerLife __instance, byte amount)
        {
            // Same for rest, we want full control over the stamina bar.
            return false;
        }
    }
}
