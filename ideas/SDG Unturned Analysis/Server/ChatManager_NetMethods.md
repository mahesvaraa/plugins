### ChatManager_NetMethods

**Кратко:**  
Автоматически сгенерированный класс бинарной NetPak-сериализации сетевых RPC для менеджера чата и голосований (`ChatManager`).

**Что хранит:**
- Методы чтения и записи сетевых пакетов голосования и сообщений чата:
  - `ReceiveVoteStart_Read` / `ReceiveVoteStart_Write`
  - `ReceiveVoteUpdate_Read` / `ReceiveVoteUpdate_Write`
  - `ReceiveVoteStop_Read` / `ReceiveVoteStop_Write`
  - `ReceiveVoteMessage_Read` / `ReceiveVoteMessage_Write`
  - `ReceiveSubmitVoteRequest_Read` / `ReceiveSubmitVoteRequest_Write`
  - `ReceiveCallVoteRequest_Read` / `ReceiveCallVoteRequest_Write`
  - `ReceiveChatEntry_Read` / `ReceiveChatEntry_Write`
  - `ReceiveChatRequest_Read` / `ReceiveChatRequest_Write`

**Основные возможности:**
- Бинарная сериализация сообщений чата (`ReceiveChatEntry`): `CSteamID owner`, `string iconURL`, `EChatMode mode`, `Color32RGB color`, `bool rich`, `string text`.
- Сериализация клиентского запроса на отправку текста (`ReceiveChatRequest`): `byte flags`, `string text`.
- Упаковка и распаковка пакетов голосования с минимальным размером сетевого оверхеда (использование одиночных бит для да/нет голосов).

**Что можно читать и менять:**
- Статические методы чтения `*_Read` и записи `*_Write`.

**Неочевидные / полезные фичи:**
- `WriteColor32RGB` упаковывает цвет чата ровно в 3 байта (RGB) без альфа-канала.
- Голосование `ReceiveSubmitVoteRequest` пакует выбор игрока (За / Против) в ровно 1 бит (`WriteBit(vote)`).

**Рекомендуемые методы:**
- Вызываются сетевым движком Unturned автоматически при трансляции RPC.

**Ограничения:**
- Внутренний сгенерированный сетевой слой NetPak.
