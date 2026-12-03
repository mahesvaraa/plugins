### DamageObjectRequestHandler

**Кратко:**  
Серверный делегат валидации и перехвата урона, наносимого разрушаемым статическим объектам карты (заборы, мосты, вышки, гидранты).

**Что хранит:**
- Сигнатуру вызова:
  `(CSteamID instigatorSteamID, Transform objectTransform, byte section, ref ushort pendingTotalDamage, ref bool shouldAllow, EDamageOrigin damageOrigin)`.

**Основные возможности:**
- Перехват урона до его нанесения через `ObjectManager.damage`.
- Идентификация поврежденной секции разрушаемого объекта (`section: byte`).
- Отмена разрушения объектов (`shouldAllow = false`) для создания неразрушимых ключевых зданий карты.
- Изменение объема урона (`ref pendingTotalDamage`).

**Что можно читать и менять:**
- Входные параметры: `instigatorSteamID`, `objectTransform`, `section`, `damageOrigin`.
- Модифицируемые аргументы: `ref pendingTotalDamage`, `ref shouldAllow`.

**Неочевидные / полезные фичи:**
- Разрешает настраивать раздельную прочность для разных секций многосоставных объектов (например, разрушение отдельных пролетов забора).

**Рекомендуемые методы:**
- Подписка: `ObjectManager.onDamageObjectRequested += OnDamageObjectRequested`.

**Ограничения:**
- Выполняется на сервере.
