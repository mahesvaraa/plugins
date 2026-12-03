using System.Collections.Generic;
using Steamworks;

namespace DynamicNPC
{
    public static class NpcRegistry
    {
        public static HashSet<CSteamID> NpcSteamIds { get; } = new HashSet<CSteamID>();
        public static Dictionary<CSteamID, UnityEngine.Color> NpcNameColors { get; } = new Dictionary<CSteamID, UnityEngine.Color>();
        public static HashSet<CSteamID> NpcDisableBlood { get; } = new HashSet<CSteamID>();

        public static bool IsNpc(CSteamID steamId)
        {
            if (NpcSteamIds.Contains(steamId))
            {
                return true;
            }

            // Дополнительная проверка по диапазону SteamID (2,000,000,000 - 3,000,000,000)
            ulong id = steamId.m_SteamID;
            return id >= 2000000000 && id <= 3000000000;
        }
    }
}
