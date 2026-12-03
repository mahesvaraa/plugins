using HarmonyLib;
using OpenMod.Unturned.Users;
using SDG.Unturned;
using UEssentialsOpenMod.Components;

namespace UEssentialsOpenMod.Patches
{
    [HarmonyPatch(typeof(Zombie))]
    [HarmonyPatch("alert")]
    [HarmonyPatch(new System.Type[]
    {
        typeof(Player)
    })]
    internal static class ZombieAlertPatch
    {
        private static bool Prefix(Player newPlayer)
        {
            try
            {
                if (newPlayer == null) return true;
                var zombieIgnoreComponent = newPlayer.GetComponent<ZombieIgnoreComponent>();
                return !(zombieIgnoreComponent?.IgnoreZombies ?? false);
            }
            catch
            {
                return true;
            }
        }
    }
}