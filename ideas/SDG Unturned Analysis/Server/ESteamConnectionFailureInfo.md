### ESteamConnectionFailureInfo

**Кратко:**  
Полный перечень кодов и диагностических причин сбоя сетевого подключения к серверу или отсоединения игрока (`Provider.connectionFailureInfo`).

**Что хранит:**
- Причины сбоев:
  - Серверные ограничения: `SHUTDOWN`, `FULL`, `WHITELISTED`, `PASSWORD`, `BANNED`, `KICKED`, `TOO_MANY_CLIENTS_WITH_SAME_IP_ADDRESS` (лимит окон с одного IP).
  - Версии и целостность: `VERSION`, `LEVEL_VERSION`, `HASH_LEVEL`, `HASH_ASSEMBLY`, `HASH_MASTER_BUNDLE`, `HASH_RESOURCES`, `ECON_HASH`, `CLIENT_MODULE_DESYNC`, `SERVER_MODULE_DESYNC`.
  - Steam Auth & VAC: `AUTH_NO_STEAM`, `AUTH_VAC_BAN`, `AUTH_TIMED_OUT`, `AUTH_NETWORK_IDENTITY_FAILURE`, `AUTH_ECON_VERIFY`.
  - Античит BattlEye: `BATTLEYE_BROKEN`, `BATTLEYE_UPDATE`, `BATTLEYE_UNKNOWN`.
  - Защита от мошенничества серверов (Fake Advertisement): `SERVER_MAP_ADVERTISEMENT_MISMATCH`, `SERVER_MAXPLAYERS_ADVERTISEMENT_MISMATCH`, `SERVER_PVP_ADVERTISEMENT_MISMATCH`, `SERVER_CAMERAMODE_ADVERTISEMENT_MISMATCH`.
  - Защита от эксплойтов и спама: `STEAM_ID_MISMATCH`, `CONNECT_RATE_LIMITING`, `BAD_PACKET_RATE_LIMITING`, `HWID_MODIFIED`.
  - Визуальный баланс: `SKIN_COLOR_WITHIN_THRESHOLD_OF_TERRAIN_COLOR` (отказ входе, если цвет кожи персонажа слишком точно сливается с текстурой травы/скал карты — защита от "невидимок").
  - Кастомные сообщения: `CUSTOM`, `CUSTOM_SHOULD_VERIFY_GAME_FILES`.

**Основные возможности:**
- Отображение локализованного окна с подробным объяснением причины отказа при попытке зайти на сервер (`MenuPlayConnectUI`).

**Что можно читать и менять:**
- Значения `ESteamConnectionFailureInfo`.
- Свойство: `Provider.connectionFailureInfo`.

**Неочевидные / полезные фичи:**
- Проверки `SERVER_*_ADVERTISEMENT_MISMATCH` автоматически защищают игроков от скам-серверов, которые рекламируют в браузере карту PEI с онлайном 24/24, а при коннекте подсовывают пустую кастомную арену.

**Рекомендуемые методы:**
- Использовать для детальной диагностики проблем подключения к серверу.

**Ограничения:**
- Корневой enum диагностики сетевого подключения.
