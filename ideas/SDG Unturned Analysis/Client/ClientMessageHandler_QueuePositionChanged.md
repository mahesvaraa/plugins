### ClientMessageHandler_QueuePositionChanged

**Кратко:**  
Клиентский сетевой обработчик изменения позиции в очереди на подключение (`EClientMessage.QueuePositionChanged`). Обновляет номер игрока в очереди ожидания слота на переполненном сервере.

**Что хранит:**
- Внутренний обработчик сетевого протокола.

**Основные возможности:**
- Чтение текущего номера в очереди: `reader.ReadUInt8(out var value)`.
- Обновление поля `Provider._queuePosition = value`.
- Вызов события для обновления интерфейса загрузки: `Provider.onQueuePositionUpdated?.Invoke()`.

**Что можно читать и менять:**
- Внутренний метод `ReadMessage(NetPakReader reader)`.
- Результат считывается в `Provider.queuePosition`.

**Неочевидные / полезные фичи:**
- Автоматически снимает флаг ожидания ответа на подключение `Provider.isWaitingForConnectResponse = false` при попадании в очередь.

**Рекомендуемые методы:**
- Подписываться на `Provider.onQueuePositionUpdated` для отрисовки кастомных экранов очереди подключения.

**Ограничения:**
- Внутренний сетевой компонент.
