### CommandNpcEvent

**Кратко:**  
Серверная чит-команда принудительного триггера события NPC диалога или катсцены (`NpcEvent <event_id>`).

**Что хранит:**
- Внутреннее имя команды `"NpcEvent"`.

**Основные возможности:**
- Проверка активности читов: `Provider.hasCheats`.
- Получение игрока, инициировавшего вызов: `PlayerTool.getSteamPlayer(executorID)`.
- Рассылка события NPC по сети:
  `NPCEventManager.BroadcastEvent(steamPlayer.player, parameter, ENPCEventReplicationMode.AuthorityAndClients)`.

**Что можно читать и менять:**
- Конструктор `CommandNpcEvent(Local newLocalization)`.

**Неочевидные / полезные фичи:**
- Запускает квестовые триггеры, анимации NPC, диалоговые реплики и внешние события карты с синхронизацией как на авторитетном сервере, так и на клиентах (`AuthorityAndClients`).

**Рекомендуемые методы:**
- Использовать для отладки сюжетных линий и скриптов NPC при разработке карт.

**Ограничения:**
- Требует включенных читов (`Provider.hasCheats`).
