### DamageVehicleRequestHandler

**Кратко:**  
Серверный делегат перехвата и валидации запросов на нанесение урона транспорту (`VehicleManager.onDamageVehicleRequested`).

**Что хранит:**
- Сигнатуру вызова:
  `(CSteamID instigatorSteamID, InteractableVehicle vehicle, ref ushort pendingTotalDamage, ref bool canRepair, ref bool shouldAllow, EDamageOrigin damageOrigin)`.

**Основные возможности:**
- Перехват урона автомобилю, вертолету или катеру до его нанесения.
- Полная отмена урона транспорту: `shouldAllow = false` (безопасные зоны, нейтральные машины, защита машин админов).
- Запрет последующего ремонта: флаг `ref bool canRepair = false` (необратимые повреждения двигателя или остова).
- Модификация урона: изменение `ref pendingTotalDamage`.
- Анализ источника урона: параметр `damageOrigin`.

**Что можно читать и менять:**
- Входные параметры: `instigatorSteamID`, `vehicle`, `damageOrigin`.
- Модифицируемые аргументы: `ref pendingTotalDamage`, `ref canRepair`, `ref shouldAllow`.

**Неочевидные / полезные фичи:**
- Флаг `canRepair` позволяет серверам создавать режим "тотального уничтожения" (Totaled Vehicle), когда поврежденный транспорт невозможно починить горелкой.

**Рекомендуемые методы:**
- Подписка: `VehicleManager.onDamageVehicleRequested += OnDamageVehicleRequested`.

**Ограничения:**
- Вызывается исключительно на стороне сервера.
