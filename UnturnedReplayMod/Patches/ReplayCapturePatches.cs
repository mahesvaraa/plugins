using System;
using HarmonyLib;
using SDG.Unturned;

namespace UnturnedReplay.Patches
{
    /// <summary>
    /// Harmony Postfix patches capturing events that do not expose public static C# delegates in Unturned.
    /// </summary>
    [HarmonyPatch(typeof(UseableGun), "fire")]
    public static class Patch_UseableGun_Fire
    {
        public static event Action<UseableGun>? OnGunFired;

        [HarmonyPostfix]
        public static void Postfix(UseableGun __instance)
        {
            try
            {
                OnGunFired?.Invoke(__instance);
            }
            catch
            {
                // Ignore any subscriber exception to never disrupt game simulation
            }
        }
    }

    [HarmonyPatch(typeof(UseableGun), "startAim")]
    public static class Patch_UseableGun_StartAim
    {
        public static event Action<UseableGun>? OnAimStarted;

        [HarmonyPostfix]
        public static void Postfix(UseableGun __instance)
        {
            try
            {
                OnAimStarted?.Invoke(__instance);
            }
            catch
            {
            }
        }
    }

    [HarmonyPatch(typeof(UseableGun), "stopAim")]
    public static class Patch_UseableGun_StopAim
    {
        public static event Action<UseableGun>? OnAimStopped;

        [HarmonyPostfix]
        public static void Postfix(UseableGun __instance)
        {
            try
            {
                OnAimStopped?.Invoke(__instance);
            }
            catch
            {
            }
        }
    }
}
