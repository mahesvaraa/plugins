using HarmonyLib;
using SDG.Unturned;
using Steamworks;

namespace SkinChanger.Patches
{
    [HarmonyPatch(typeof(SteamPlayer))]
    [HarmonyPatch(nameof(SteamPlayer.getItemSkinItemDefID))]
    public static class SteamPlayerPatch
    {
        [HarmonyPrefix]
        public static bool Prefix(SteamPlayer __instance, ushort itemID, ref int itemdefid, ref bool __result)
        {
            if (SkinChangerPlugin.Instance == null)
                return true;

            if (SkinChangerPlugin.Instance.TryGetPlayerSkin(__instance.playerID.steamID, itemID, out int customSkinId))
            {
                itemdefid = customSkinId;
                __result = true;
                return false; // Skip original
            }

            return true;
        }
    }
}
