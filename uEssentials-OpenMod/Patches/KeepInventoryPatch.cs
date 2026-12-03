using HarmonyLib;
using SDG.Unturned;
using UEssentialsOpenMod.Services;
using UEssentialsOpenMod.Helpers;
using UEssentialsOpenMod.API;

namespace UEssentialsOpenMod.Patches
{
    [HarmonyPatch]
    internal static class KeepInventoryPatch
    {
        private static bool IsKeepInventory(Player player)
        {
            var godVanishService = Service.GetService<IGodVanishService>();
            if (godVanishService == null) return false;

            return godVanishService.IsKeepInventoryEnabled(player.channel.owner.playerID.steamID.m_SteamID.ToString());
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(PlayerInventory), "onLifeUpdated")]
        private static bool PrefixInventoryOnLifeUpdated(PlayerInventory __instance, bool isDead)
        {
            if (isDead && IsKeepInventory(__instance.player))
            {
                // When dead, we don't want to lose items
                return false;
            }
            // When isDead is false (respawn), we want the original method to run (bestowLoadout etc)
            return true;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(PlayerClothing), "onLifeUpdated")]
        private static bool PrefixClothingOnLifeUpdated(PlayerClothing __instance, bool isDead)
        {
            if (isDead && IsKeepInventory(__instance.player))
            {
                return false;
            }
            return true;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(PlayerSkills), "onLifeUpdated")]
        private static bool PrefixSkillsOnLifeUpdated(PlayerSkills __instance, bool isDead)
        {
            if (isDead && IsKeepInventory(__instance.player))
            {
                return false;
            }
            return true;
        }
    }
}
