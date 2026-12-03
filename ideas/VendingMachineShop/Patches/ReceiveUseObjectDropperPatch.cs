using HarmonyLib;
using SDG.Unturned;

namespace VendingMachineShop.Patches
{
    [HarmonyPatch(typeof(ObjectManager), "ReceiveUseObjectDropper")]
    public static class ReceiveUseObjectDropperPatch
    {
        [HarmonyPrefix]
        public static bool Prefix(in ServerInvocationContext context, byte x, byte y, ushort index)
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

            // Дистанция проверки (до 20м / sqrMagnitude 400)
            if ((levelObj.transform.position - player.transform.position).sqrMagnitude > 400f)
            {
                return true;
            }

            InteractableObjectDropper dropper = levelObj.interactable as InteractableObjectDropper;
            if (dropper == null)
            {
                return true;
            }

            // Перехватываем взаимодействие с торговым автоматом:
            // Находим или регистрируем настройки конкретного автомата по его позиции
            var machine = VendingManager.GetOrCreateMachine(dropper.transform.position);

            // Вместо стандартного дропа консервы на землю открываем витрину-хранилище конкретного автомата
            VendingManager.OpenVendingStorage(player, machine);

            // Возвращаем false, чтобы заглушить стандартный дроп и кулдаун
            return false;
        }
    }
}
