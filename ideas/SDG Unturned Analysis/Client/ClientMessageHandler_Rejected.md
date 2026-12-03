### ClientMessageHandler_Rejected

**Кратко:**  
Клиентский обработчик отказа сервера в подключении (`EClientMessage.Rejected`). Сопоставляет тип отказа `ESteamRejection` с локализованной причиной сбоя и прерывает соединение.

**Что хранит:**
- Внутренний обработчик сетевого протокола.

**Основные возможности:**
- Чтение кода отказа (`ESteamRejection`) и поясняющей строки (`string`).
- Трансляция причин отказа в статус `Provider._connectionFailureInfo`:
  - `WRONG_PASSWORD`, `WHITELISTED`, `SERVER_FULL`, `WRONG_VERSION`.
  - Несовпадение хешей файлов: `WRONG_HASH_LEVEL`, `WRONG_HASH_ASSEMBLY`, `WRONG_HASH_MASTER_BUNDLE`, `WRONG_HASH_ECON`.
  - Авторизация Steam: `AUTH_VAC_BAN`, `AUTH_NO_STEAM`, `AUTH_TIMED_OUT`, `STEAM_ID_MISMATCH`.
  - Сетевые фильтры и лимиты: `PING`, `CONNECT_RATE_LIMITING`, `TOO_MANY_CLIENTS_WITH_SAME_IP_ADDRESS`.
  - Кастомные отказы от серверных плагинов: `PLUGIN` с выводом кастомного текста.
- Безопасный разрыв соединения через `Provider.RequestDisconnect(...)`.

**Что можно читать и менять:**
- Внутренний метод `ReadMessage(NetPakReader reader)`.

**Неочевидные / полезные фичи:**
- Поддерживает расширенную причину `ESteamRejection.PLUGIN`: если серверный плагин (например, система регистрации или анти-VPN) отклоняет игрока, переданная сервером строка пояснения сохраняется в `Provider.connectionFailureReason` и выводится пользователю на экран.

**Рекомендуемые методы:**
- Обрабатывается автоматически при вызове `Provider.reject` на сервере.

**Ограничения:**
- Внутренний сетевой обработчик.
