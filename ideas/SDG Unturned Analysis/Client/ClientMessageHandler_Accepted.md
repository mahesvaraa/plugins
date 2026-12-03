### ClientMessageHandler_Accepted

**Кратко:**  
Клиентский сетевой обработчик сообщения подтверждения подключения от сервера (`EClientMessage.Accepted`). Инициализирует античит BattlEye, синхронизирует игровой конфиг сервера (`ModeConfigData`), параметры отдачи/баллистики, таймеры и регистрирует сервер в Steam.

**Что хранит:**
- Целевой адрес подключения для Steam Rich Presence (`RichPresenceConnectionTarget: string`).
- Событие завершения получения конфига: `OnGameplayConfigReceived`.

**Основные возможности:**
- Чтение сетевого пакета: `ReadMessage(NetPakReader reader)`.
- Инициализация и связывание нативной библиотеки античита BattlEye (`BEClient_x64.so` / `BEClient.dll`).
- Прием полного набора серверных настроек:
  - Максимальный уровень ремонта (`Repair_Level_Max`).
  - Флаги HUD: маркеры попаданий (`Hitmarkers`), прицел (`Crosshair`), карта (`Chart`), спутник (`Satellite`), компас, групповой HUD.
  - Настройки геймплея: `Friendly_Fire`, `Can_Suicide`, вид от третьего лица `Allow_Shoulder_Camera`, баллистика пуль.
  - Ограничения построек: `Allow_Freeform_Buildables`, застройка транспорта, дистанция баррикад от корпуса.
  - Множители отдачи и разброса от первого и третьего лица (`FirstPerson_RecoilMultiplier`, `ThirdPerson_SpreadMultiplier`).
  - Таймеры: время выхода из игры (`Timer_Exit`), респавна (`Timer_Respawn`), телепортации домой (`Timer_Home`).
- Добавление сервера в историю серверов Steam (`SteamMatchmaking.AddFavoriteGame`).
- Вызов события подключения `Provider.onClientConnected`.

**Что можно читать и менять:**
- Статическое свойство `RichPresenceConnectionTarget`.
- Подписка на событие `OnGameplayConfigReceived`.

**Неочевидные / полезные фичи:**
- Поддерживает Fake IP (Steam Networking Sockets): если сервер использует Fake IP, адрес декодируется через `SteamNetworkingUtils.IsFakeIPv4` и форматируется для Steam Rich Presence.
- Автоматически покидает лобби меню при успешном подключении к серверу.

**Рекомендуемые методы:**
- Подписываться на `ClientMessageHandler_Accepted.OnGameplayConfigReceived` в клиентских плагинах/модах для адаптации UI под серверные настройки сложности.

**Ограничения:**
- Внутренний обработчик сетевого протокола.
