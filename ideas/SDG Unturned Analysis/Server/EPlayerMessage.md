### EPlayerMessage

**Кратко:**  
Полный перечень серверных системных уведомлений, предупреждений об ошибках строительства и всплывающих подсказок на экране игрока (`PlayerUI.message`).

**Что хранит:**
- Категории системных сообщений:
  - Ошибки строительства: `BLOCKED`, `PILLAR`, `ROOF`, `WALL`, `GROUND`, `BOUNDS`, `BUILD_ON_OCCUPIED_VEHICLE`, `CANNOT_BUILD_WHILE_SEATED`, `CANNOT_BUILD_ON_VEHICLE`, `TOO_FAR_FROM_HULL`, `PLACEMENT_OBSTRUCTED_BY_GROUND`, `INSIDE_NO_STRUCTURES_VOLUME`.
  - Доступ и замки: `LOCKED` (заперто чужим замком), `CLAIM` (приватизация кровати), `BED_CLAIMED`, `BUSY`.
  - Взаимодействие с миром: `DOOR_OPEN`, `DOOR_CLOSE`, `FIRE_ON / OFF`, `GENERATOR_ON / OFF`, `WATER`, `FUEL`, `EMPTY`, `FULL`, `TALK`, `INTERACT`, `CLIMB`.
  - Транспорт: `VEHICLE_ENTER`, `VEHICLE_EXIT`, `VEHICLE_LOCKED`, `NOT_PAINTABLE`.
  - Зоны и окружение: `SAFEZONE_ON / OFF`, `DEADZONE_ON / OFF`, `UNDERWATER`, `MOON_ON / OFF` (кровавая луна).
  - Сюжет и кастомные сообщения: `NPC_CUSTOM` (вывод произвольного текста от NPC/плагина).
  - Обучение: обширная группа сообщений `TUTORIAL_*`.

**Основные возможности:**
- Отправка сервером всплывающих уведомлений на экран клиента через RPC: `PlayerUI.message(EPlayerMessage message)`.
- Упаковка в 7 бит через `EPlayerMessage_NetEnum`.

**Что можно читать и менять:**
- Значения `EPlayerMessage`.

**Неочевидные / полезные фичи:**
- Сообщение `CANNOT_BUILD_WHILE_SEATED` было добавлено как анти-эксплойт, чтобы игроки не могли строить баррикады, сидя внутри машины и просовывая камеру сквозь текстуры чужой базы.
- Сообщение `NPC_CUSTOM` позволяет серверным плагинам выводить кастомные всплывающие подсказки с динамическим текстом.

**Рекомендуемые методы:**
- Использовать `PlayerUI.message` для отправки стандартизированных игровых предупреждений.

**Ограничения:**
- Корневой enum системных сообщений игроку.
