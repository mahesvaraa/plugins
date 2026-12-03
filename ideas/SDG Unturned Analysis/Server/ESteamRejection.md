### ESteamRejection

**Кратко:**  
Серверное перечисление причин отклонения подключения клиента на стадии сетевого рукопожатия (Handshake Rejection).

**Что хранит:**
- Причины отклонения:
  - `SERVER_FULL` — на сервере нет свободных слотов.
  - `WRONG_PASSWORD` — неверный пароль сервера.
  - `WRONG_VERSION` — несовпадение версии игры между клиентом и сервером.
  - Несовпадение хешей файлов: `WRONG_HASH_LEVEL`, `WRONG_HASH_ASSEMBLY`, `WRONG_HASH_ECON`, `WRONG_HASH_MASTER_BUNDLE`, `WRONG_HASH_RESOURCES`.
  - Валидация никнейма: `NAME_PLAYER_SHORT`, `NAME_PLAYER_LONG`, `NAME_PLAYER_INVALID`, `NAME_PLAYER_NUMBER`.
  - Модули и плагины: `CLIENT_MODULE_DESYNC`, `SERVER_MODULE_DESYNC`, `PLUGIN`.
  - Очередь и сессии: `ALREADY_PENDING`, `ALREADY_CONNECTED`, `NOT_PENDING`, `LATE_PENDING`.
  - Безопасность и античит: `AUTH_VERIFICATION`, `AUTH_VAC_BAN`, `AUTH_NETWORK_IDENTITY_FAILURE`, `STEAM_ID_MISMATCH`, `CONNECT_RATE_LIMITING`, `BAD_PACKET_RATE_LIMITING`.
  - Ограничение клонов: `TOO_MANY_CLIENTS_WITH_SAME_IP_ADDRESS`.
  - Маскировка: `SKIN_COLOR_WITHIN_THRESHOLD_OF_TERRAIN_COLOR`.

**Основные возможности:**
- Отправка сервером клиенту компактного кода отказа в пакете отклонения при коннекте.
- Упаковка в 6 бит через `ESteamRejection_NetEnum`.

**Что можно читать и менять:**
- Значения `ESteamRejection`.

**Неочевидные / полезные фичи:**
- Код `STEAM_ID_MISMATCH` предотвращает атаку на исчерпание слотов очереди сервера поддельными SteamID (Queue Flooding Exploit).

**Рекомендуемые методы:**
- Использовать при фильтрации и валидации подключающихся игроков в `Provider.reject`.

**Ограничения:**
- Корневой серверный enum отказа в подключении.
