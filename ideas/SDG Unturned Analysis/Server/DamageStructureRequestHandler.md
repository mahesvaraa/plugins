### DamageStructureRequestHandler

**Кратко:**  
Серверный делегат валидации и перехвата урона фундаментам, стенам, крышам и столбам построек игроков (`StructureManager.onDamageStructureRequested`).

**Что хранит:**
- Сигнатуру вызова:
  `(CSteamID instigatorSteamID, Transform structureTransform, ref ushort pendingTotalDamage, ref bool shouldAllow, EDamageOrigin damageOrigin)`.

**Основные возможности:**
- Перехват урона до его нанесения структуре.
- Полная отмена урона постройкам: `shouldAllow = false` (мирное время, анти-рейд защита в офлайне, защитные купола).
- Корректировка урона постройкам: `ref pendingTotalDamage`.
- Идентификация оружия и источника: `damageOrigin`.

**Что можно читать и менять:**
- Входные параметры: `instigatorSteamID`, `structureTransform`, `damageOrigin`.
- Модифицируемые аргументы: `ref pendingTotalDamage`, `ref shouldAllow`.

**Неочевидные / полезные фичи:**
- Позволяет плагинам реализовывать защиту от оффлайн-рейдов (Offline Raid Protection): если владельцы базы не в сети, `shouldAllow` выставляется в `false`.

**Рекомендуемые методы:**
- Подписка: `StructureManager.onDamageStructureRequested += OnDamageStructureRequested`.

**Ограничения:**
- Вызывается исключительно на сервере.
