using HarmonyLib;
using SDG.Unturned;

namespace LootableFurniture.Patches
{
    [HarmonyPatch(typeof(ObjectManager), nameof(ObjectManager.ReceiveToggleObjectBinaryStateRequest))]
    public static class ReceiveToggleObjectBinaryStatePatch
    {
        [HarmonyPrefix]
        public static bool Prefix(in ServerInvocationContext context, byte x, byte y, ushort index, bool isUsed)
        {
            if (!Regions.checkSafe(x, y))
            {
                return true;
            }

            Player player = context.GetPlayer();
            if (player == null || player.life.isDead)
            {
                return true;
            }

            if (index >= LevelObjects.objects[x, y].Count)
            {
                return true;
            }

            LevelObject levelObj = LevelObjects.objects[x, y][index];
            if (levelObj == null || levelObj.transform == null)
            {
                return true;
            }

            // Проверка дистанции (максимум 20м / 400 кв.м)
            if ((levelObj.transform.position - player.transform.position).sqrMagnitude > 400f)
            {
                return true;
            }

            InteractableObjectBinaryState interactable = levelObj.interactable as InteractableObjectBinaryState;
            if (interactable == null)
            {
                return true;
            }

            if (FurnitureManager.Instance == null)
            {
                return true;
            }

            // Передаем управление в менеджер мебели:
            // Если объект настроен как запертый/лутаемый шкаф, метод возвращает false
            return FurnitureManager.Instance.TryInteract(player, x, y, index, levelObj, isUsed);
        }
    }
}
