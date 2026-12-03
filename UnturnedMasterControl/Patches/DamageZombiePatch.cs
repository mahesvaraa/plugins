using HarmonyLib;
using SDG.Unturned;
using UnturnedMasterControl.Models;
using UnturnedMasterControl.Services;
using OpenMod.Core.Ioc;
using System;

namespace UnturnedMasterControl.Patches
{
    [HarmonyPatch(typeof(DamageTool))]
    [HarmonyPatch("damageZombie")]
    public static class DamageZombiePatch
    {
        [HarmonyPrefix]
        public static void Prefix(ref DamageZombieParameters parameters)
        {
            try 
            {
                var plugin = UnturnedMasterControlPlugin.Instance;
                if (plugin == null) return;

                var configService = plugin.ConfigService;
                if (configService == null) return;

                var settings = configService.GetConfig<ZombieSettings>("Zombie");
                if (settings != null)
                {
                    // Logic to adjust damage based on settings
                }
            }
            catch (Exception) { /* Ignore errors during early load */ }
        }
    }
}
