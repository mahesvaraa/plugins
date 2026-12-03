### DamageTireRequestHandler

**Кратко:**  
Серверный делегат перехвата и валидации запросов на пробитие колес/шин наземного транспорта (`VehicleManager.onDamageTireRequested`).

**Что хранит:**
- Сигнатуру вызова:
  `(CSteamID instigatorSteamID, InteractableVehicle vehicle, int tireIndex, ref bool shouldAllow, EDamageOrigin damageOrigin)`.

**Основные возможности:**
- Перехват урона конкретному колесу машины по индексу `tireIndex`.
- Запрет прокалывания шин: `shouldAllow = false` (бронированные шины, защита транспорта в сейфзонах).
- Определение источника: выстрелы, наезд на шипы (Caltrops) или мины.

**Что можно читать и менять:**
- Входные данные: `instigatorSteamID`, `vehicle`, `tireIndex`, `damageOrigin`.
- Модифицируемый аргумент: `ref shouldAllow`.

**Неочевидные / полезные фичи:**
- Позволяет создавать бронированные колеса для военной техники или плагины гаражного тюнинга без модификации префабов Unity.

**Рекомендуемые методы:**
- Подписка: `VehicleManager.onDamageTireRequested += OnDamageTireRequested`.

**Ограничения:**
- Серверный делегат защиты колес транспорта.
