using HarmonyLib;
using SDG.Unturned;
using UEssentialsOpenMod.Components;

namespace UEssentialsOpenMod.Patches
{
    [HarmonyPatch(typeof(PlayerManager))]
    [HarmonyPatch("IsPlayerCulledAtPosition")]
    internal static class VanishVisibilityPatch
    {
        private static void Postfix(SteamPlayer testPlayer, SteamPlayer viewer, ref bool __result)
        {
            if (__result) return; // Already culled

            if (testPlayer == null || viewer == null || testPlayer == viewer) return;

            // Use the component we already have for zombie ignore
            var zombieIgnore = testPlayer.player.GetComponent<ZombieIgnoreComponent>();
            if (zombieIgnore != null && zombieIgnore.IgnoreZombies)
            {
                // Vanished players are culled for everyone except:
                // 1. Themselves (handled by testPlayer == viewer)
                // 2. Group members
                if (testPlayer.isMemberOfSameGroupAs(viewer))
                {
                    return;
                }

                // 3. Admins with spectator overlay (optional, but good for moderation)
                // Fallback to viewer.isAdmin if AdminUsageFlags is not available in the current Unturned version
                if (viewer.isAdmin)
                {
                    return;
                }

                __result = true;
            }
        }
    }
}
