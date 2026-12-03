### GroupManager

**Кратко:**  
Ключевой серверный менеджер динамических групп и кланов игроков в Unturned, отвечающий за создание кланов, учет участников, задержку выхода из группы (анти-предательство/анти-комбатлог) и сохранение данных в файл `Groups.dat`.

**Что хранит:**
- Внутреннее состояние групп:
  - `knownGroups: Dictionary<CSteamID, GroupInfo>` — реестр всех существующих на сервере групп.
  - `availableGroupID: CSteamID` — счетчик для генерации уникальных SteamID новых групп.
  - `queuedExits: List<QueuedGroupExit>` — очередь игроков, ожидающих таймера выхода из группы.
  - `SAVEDATA_VERSION = 3` — версия структуры сохранения.
- Сетевые RPC:
  - `SendGroupInfo: ClientStaticMethod<CSteamID, string, uint>` — отправка информации о группе клиентам.
- Событие:
  - `groupInfoReady: GroupInfoReadyHandler`.

**Основные возможности:**
- Управление группами:
  - `generateUniqueGroupID()` — инкрементная генерация псевдо-SteamID аккаунта типа `k_EAccountTypeConsoleUser`.
  - `addGroup(groupID, name)` — регистрация нового клана.
  - `getGroupInfo(groupID)` — поиск группы по ID.
  - `getOrAddGroup(groupID, name, out wasCreated)` — получение или создание группы.
  - `deleteGroup(groupID)` — удаление клана, отмена ожидающих выходов и принудительный роспуск всех участников (`quests.leaveGroup(force: true)`).
- Очередь выхода из группы с таймером (Anti-Backstab):
  `requestGroupExit(Player player)`
  - Если на сервере настроен таймер `GameplayConfigData.Timer_Leave_Group > 0`, игрок помещается в `queuedExits`.
  - Отправляет желтое предупреждение в чат всем соклановцам: `alertGroupmatesTimer` с указанием оставшихся секунд.
  - Метод `cancelGroupExit(player)` позволяет игроку отменить выход.
  - В цикле `tickGroupExitQueue(deltaTime)` по истечении таймера игрок автоматически покидает группу (`alertGroupmatesLeft` + `quests.leaveGroup()`).
- Сетевая репликация RPC:
  - `sendGroupInfo(transportConnection, group)` — надежная передача данных группы клиенту через `SendGroupInfo.Invoke`.
  - `[SteamCall] ReceiveGroupInfo(groupID, name, members)` — прием и кэширование информации о группе на клиенте.
- Сохранение и загрузка:
  - `save()` / `load()` — сериализация всех активных групп с количеством участников >= 1 в бинарный файл `LevelSavedata.openRiver("/Groups.dat")`.

**Что можно читать и менять:**
- Статические методы: `getGroupInfo`, `addGroup`, `deleteGroup`, `requestGroupExit`, `cancelGroupExit`.
- Подписка на событие `groupInfoReady`.

**Неочевидные / полезные фичи:**
- При удалении группы метод `CancelAllQueuedExitsForGroup` мгновенно очищает таймеры выхода из очереди, предотвращая зависание невалидных ссылок.
- Группы с 0 участников автоматически отфильтровываются при вызове `save()` и не сохраняются на диск, очищая серверную базу данных от заброшенных кланов.

**Рекомендуемые методы:**
- Использовать как основной серверный API для интеграции клановых систем, веб-панелей и альянсов.

**Ограничения:**
- Полнофункциональная логика управления группами и сохранения работает на сервере (`Provider.isServer`).
