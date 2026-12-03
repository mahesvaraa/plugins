using HarmonyLib;
using SDG.Unturned;

namespace HomingMissiles.Patches
{
    [HarmonyPatch(typeof(UseableGun))]
    public static class UseableGunPatches
    {
        /// <summary>
        /// Обновление системы захвата цели для игрока при прицеливании
        /// </summary>
        [HarmonyPatch("Update")]
        [HarmonyPostfix]
        public static void UpdatePostfix(UseableGun __instance)
        {
            if (!Provider.isServer) return;

            var plugin = HomingMissilesPlugin.Instance;
            if (plugin?.Config == null) return;

            TargetLockManager.UpdatePlayerLock(__instance.player, plugin.Config);
        }
    }
}
