### InteractableSafezone

**Кратко:**  
Ключевой серверный компонент излучателя безопасной зоны (Safezone Radiator), генерирующий вокруг себя защитный купол радиусом 24 метра, блокирующий спавн зомби и запрещающий стрельбу и удары оружием.

**Что хранит:**
- Наследует `InteractablePower`.
- Состояние:
  - `_isPowered: bool` — включен ли радиатор.
  - `engine: Transform` — визуальный узел излучателя.
  - `bubble: SafezoneBubble` — зарегистрированный на сервере купол безопасности.
- Сетевые RPC:
  - `SendPowered: ClientInstanceMethod<bool>`, `SendToggleRequest: ServerInstanceMethod<bool>`.

**Основные возможности:**
- Генерация безопасной зоны (`updateBubble`):
  - При наличии электропитания и включенном тумблере (`base.isWired && isPowered`) регистрирует купол: `SafezoneManager.registerBubble(base.transform.position, 24f)`.
  - Условие: радиатор безопасности разрешено активировать только стационарно на земле (`!base.IsChildOfVehicle`), установка на транспорт запрещена для предотвращения создания неуязвимых подвижных танков.
  - При обесточивании генератора защитный купол снимается (`SafezoneManager.deregisterBubble`).
- Взаимодействие игрока:
  - `checkHint`: `EPlayerMessage.SPOT_ON` / `EPlayerMessage.SPOT_OFF`.
  - Запрос тумблера: `ClientToggle()` -> серверный RPC `ReceiveToggleRequest` (лимит 2 Гц, дистанция <= 20м).
  - Серверный вызов `BarricadeManager.ServerSetSafezonePoweredInternal` и щелчок переключателя `EffectManager.TriggerFiremodeEffect`.

**Что можно читать и менять:**
- Свойство `isPowered`.
- Методы: `updatePowered(newPowered)`, `ClientToggle()`.

**Неочевидные / полезные фичи:**
- Внутри купола `SafezoneBubble` зомби мгновенно погибают или не могут заспавниться, а игроки автоматически убирают оружие из рук и не получают урон от других игроков в мирных зонах.

**Рекомендуемые методы:**
- Использовать для создания защищенных хабов, торговых постов и клановых баз.

**Ограничения:**
- Серверный компонент радиатора безопасной зоны.
