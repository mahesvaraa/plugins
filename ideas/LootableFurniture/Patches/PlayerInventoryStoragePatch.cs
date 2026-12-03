using HarmonyLib;
using SDG.Unturned;

namespace LootableFurniture.Patches
{
    [HarmonyPatch(typeof(PlayerInventory))]
    public static class PlayerInventoryStoragePatch
    {
        [HarmonyPostfix]
        [HarmonyPatch(nameof(PlayerInventory.closeStorage))]
        public static void CloseStorage_Postfix(PlayerInventory __instance)
        {
            Player player = __instance?.player;
            if (player != null && FurnitureManager.Instance != null)
            {
                FurnitureManager.Instance.CloseSession(player);
            }
        }
    }
}
