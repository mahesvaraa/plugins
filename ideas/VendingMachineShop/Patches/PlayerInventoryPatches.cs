using System;
using HarmonyLib;
using SDG.Unturned;
using UnityEngine;

namespace VendingMachineShop.Patches
{
    [HarmonyPatch(typeof(PlayerInventory))]
    public static class PlayerInventoryPatches
    {
        public struct DragState
        {
            public bool IsVendingPurchase;
            public ushort ItemId;
            public byte X;
            public byte Y;
            public byte Rot;
            public byte Amount;
        }

        [ThreadStatic]
        private static DragState s_CurrentDragState;

        [HarmonyPrefix]
        [HarmonyPatch(nameof(PlayerInventory.ReceiveDragItem))]
        public static bool ReceiveDragItem_Prefix(
            PlayerInventory __instance,
            byte page_0, byte x_0, byte y_0,
            byte page_1, byte x_1, byte y_1, byte rot_1)
        {
            s_CurrentDragState = default;

            Player player = __instance.player;
            if (player == null || !VendingManager.TryGetSession(player, out var session))
            {
                return true;
            }

            var plugin = VendingMachineShopPlugin.Instance;
            var msgs = plugin?.PluginConfig?.Messages;

            // 1. Попытка положить предмет ИЗ своего инвентаря В торговый автомат
            if (page_1 == PlayerInventory.STORAGE)
            {
                if (msgs != null && !string.IsNullOrEmpty(msgs.CannotStoreInVending))
                {
                    ChatManager.serverSendMessage(msgs.CannotStoreInVending, Color.red, null, player.channel.owner, EChatMode.SAY, null, true);
                }
                return false;
            }

            // 2. Покупка: перетаскивание предмета ИЗ автомата В инвентарь игрока
            if (page_0 == PlayerInventory.STORAGE && page_1 < PlayerInventory.STORAGE)
            {
                byte index = __instance.items[page_0].getIndex(x_0, y_0);
                if (index == byte.MaxValue)
                {
                    return false;
                }

                ItemJar jar = __instance.items[page_0].getItem(index);
                if (jar == null || jar.item == null)
                {
                    return false;
                }

                var itemCfg = VendingManager.FindConfigItem(session, jar.item.id);
                uint cost = itemCfg?.CostExp ?? 10;

                // Проверка баланса опыта игрока
                if (player.skills.experience < cost)
                {
                    if (msgs != null && !string.IsNullOrEmpty(msgs.NotEnoughExp))
                    {
                        string msg = string.Format(msgs.NotEnoughExp, cost, player.skills.experience);
                        ChatManager.serverSendMessage(msg, Color.red, null, player.channel.owner, EChatMode.SAY, null, true);
                    }

                    // Синхронизируем состояние хранилища обратно клиенту
                    __instance.sendStorage();
                    return false;
                }

                // Списываем опыт за покупку
                player.skills.askSpend(cost);

                // Уведомление об успешной покупке
                if (msgs != null && !string.IsNullOrEmpty(msgs.PurchaseSuccess))
                {
                    ItemAsset asset = jar.GetAsset();
                    string itemName = asset?.itemName ?? "Товар";
                    string msg = string.Format(msgs.PurchaseSuccess, itemName, cost);
                    ChatManager.serverSendMessage(msg, Color.green, null, player.channel.owner, EChatMode.SAY, null, true);
                }

                // Запоминаем параметры товара для мгновенного восстановления в Postfix
                s_CurrentDragState = new DragState
                {
                    IsVendingPurchase = true,
                    ItemId = jar.item.id,
                    X = x_0,
                    Y = y_0,
                    Rot = jar.rot,
                    Amount = itemCfg?.Amount ?? 1
                };
            }

            return true;
        }

        [HarmonyPostfix]
        [HarmonyPatch(nameof(PlayerInventory.ReceiveDragItem))]
        public static void ReceiveDragItem_Postfix(PlayerInventory __instance)
        {
            if (!s_CurrentDragState.IsVendingPurchase)
            {
                return;
            }

            Player player = __instance.player;
            if (player == null || !VendingManager.IsPlayerInVendingSession(player))
            {
                return;
            }

            // Восполняем предмет на витрине автомата
            try
            {
                Item restoredItem = new Item(s_CurrentDragState.ItemId, s_CurrentDragState.Amount, 100);
                __instance.items[PlayerInventory.STORAGE].addItem(
                    s_CurrentDragState.X,
                    s_CurrentDragState.Y,
                    s_CurrentDragState.Rot,
                    restoredItem);
            }
            catch (Exception ex)
            {
                UnturnedLog.exception(ex, "Failed to restock item in vending storage:");
            }
            finally
            {
                s_CurrentDragState = default;
            }
        }

        // Блокируем перемещение/смену мест товаров внутри витрины автомата
        [HarmonyPrefix]
        [HarmonyPatch(nameof(PlayerInventory.ReceiveSwapItem))]
        public static bool ReceiveSwapItem_Prefix(
            PlayerInventory __instance,
            byte page_0, byte x_0, byte y_0, byte rot_0,
            byte page_1, byte x_1, byte y_1, byte rot_1)
        {
            Player player = __instance.player;
            if (player != null && VendingManager.IsPlayerInVendingSession(player))
            {
                if (page_0 == PlayerInventory.STORAGE || page_1 == PlayerInventory.STORAGE)
                {
                    return false;
                }
            }
            return true;
        }

        // Блокируем выбрасывание предметов из автомата прямо на землю
        [HarmonyPrefix]
        [HarmonyPatch(nameof(PlayerInventory.ReceiveDropItem))]
        public static bool ReceiveDropItem_Prefix(PlayerInventory __instance, byte page, byte x, byte y)
        {
            Player player = __instance.player;
            if (player != null && VendingManager.IsPlayerInVendingSession(player))
            {
                if (page == PlayerInventory.STORAGE)
                {
                    return false;
                }
            }
            return true;
        }

        // Закрытие сессии автомата при выходе из инвентаря
        [HarmonyPostfix]
        [HarmonyPatch(nameof(PlayerInventory.closeStorage))]
        public static void CloseStorage_Postfix(PlayerInventory __instance)
        {
            Player player = __instance.player;
            if (player != null)
            {
                VendingManager.CloseSession(player);
            }
        }
    }
}
