#nullable enable
using HarmonyLib;
using SDG.Unturned;
using UEssentialsOpenMod.Services;
using UEssentialsOpenMod.Helpers;
using UEssentialsOpenMod.API;

namespace UEssentialsOpenMod.Patches
{
    [HarmonyPatch(typeof(PlayerSkills))]
    internal static class SkillLossPatch
    {
        [HarmonyPrefix]
        [HarmonyPatch("CanDecreaseLevelOfSkill")]
        private static bool PrefixCanDecreaseLevelOfSkill(PlayerSkills __instance, ref bool __result)
        {
            var godVanishService = Service.GetService<IGodVanishService>();
            if (godVanishService == null) return true;

            string steamId = __instance.channel.owner.playerID.steamID.m_SteamID.ToString();
            if (godVanishService.IsMaxSkillsPersistent(steamId))
            {
                __result = false; // Cannot decrease level
                return false; // Skip original method
            }

            return true;
        }

        private static uint _tempExperience;
        private static byte[][]? _tempSkills;

        [HarmonyPrefix]
        [HarmonyPatch("onLifeUpdated")]
        private static void PrefixOnLifeUpdated(PlayerSkills __instance, bool isDead)
        {
            if (!isDead || !Provider.isServer) return;

            var godVanishService = Service.GetService<IGodVanishService>();
            if (godVanishService == null) return;

            string steamId = __instance.channel.owner.playerID.steamID.m_SteamID.ToString();
            if (godVanishService.IsMaxSkillsPersistent(steamId))
            {
                _tempExperience = __instance.experience;
                
                _tempSkills = new byte[__instance.skills.Length][];
                for (int i = 0; i < __instance.skills.Length; i++)
                {
                    _tempSkills[i] = new byte[__instance.skills[i].Length];
                    for (int j = 0; j < __instance.skills[i].Length; j++)
                    {
                        _tempSkills[i][j] = __instance.skills[i][j].level;
                    }
                }
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch("onLifeUpdated")]
        private static void PostfixOnLifeUpdated(PlayerSkills __instance, bool isDead, ref uint ____experience)
        {
            if (!isDead || !Provider.isServer) return;

            var godVanishService = Service.GetService<IGodVanishService>();
            if (godVanishService == null) return;

            string steamId = __instance.channel.owner.playerID.steamID.m_SteamID.ToString();
            if (godVanishService.IsMaxSkillsPersistent(steamId))
            {
                ____experience = _tempExperience;

                if (_tempSkills != null)
                {
                    for (int i = 0; i < __instance.skills.Length; i++)
                    {
                        if (i >= _tempSkills.Length) break;
                        for (int j = 0; j < __instance.skills[i].Length; j++)
                        {
                            if (j >= _tempSkills[i].Length) break;
                            __instance.skills[i][j].level = _tempSkills[i][j];
                        }
                    }
                    
                    // Trigger network update
                    for (byte i = 0; i < __instance.skills.Length; i++)
                    {
                        byte[] levels = new byte[__instance.skills[i].Length];
                        for (int j = 0; j < levels.Length; j++)
                        {
                            levels[j] = __instance.skills[i][j].level;
                        }
                        __instance.channel.send("tellSkills", ESteamCall.ALL, ESteamPacket.UPDATE_RELIABLE_BUFFER, i, levels);
                    }
                }
            }
        }
    }
}
