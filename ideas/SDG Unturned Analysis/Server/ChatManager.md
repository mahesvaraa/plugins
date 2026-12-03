### ChatManager

**Кратко:**  
Центральный серверный и клиентский менеджер внутриигрового текстового чата и системы голосований (Vote Kick). Обеспечивает прием сообщений, выполнение чат-команд администраторов (`@` и `/`), форматирование сообщений с префиксами рангов плагинов, фильтрацию спама/нецензурной лексики и рассылку сетевых пакетов.

**Что хранит:**
- Максимальную длину сообщения: `MAX_MESSAGE_LENGTH = 512`.
- Интервал анти-спама: `chatrate = 0.25f` (4 сообщения в секунду максимум).
- Настройки приветственного сообщения сервера: `welcomeText: string`, `welcomeColor: Color`.
- Настройки голосования: `voteAllowed`, `votePassCooldown`, `voteFailCooldown`, `voteDuration`, `votePercentage`, `votePlayers`.
- Состояние текущего голосования: `isVoting`, `voteYes`, `voteNo`, `voteTarget`, `votes`.
- Историю полученных сообщений на клиенте: `receivedChatHistory: List<ReceivedChatMessage>`.
- Делегаты и события:
  - `onChatMessageReceived`: клиентское событие получения сообщения.
  - `onChatted`: **главное серверное событие отправки сообщения игроком**.
  - `onServerSendingMessage`: форматирование плейсхолдера `%SPEAKER%` персонально для получателя.
  - `onServerFormattingMessage`: глобальное форматирование префиксов рангов и ролей на сервере.
  - `onCheckPermissions`: проверка разрешений на выполнение чат-команд.
  - `onVotingStart`, `onVotingUpdate`, `onVotingStop`, `onVotingMessage`.

**Основные возможности:**
- Отправка серверных системных сообщений всем игрокам или конкретному клиенту:
  - `serverSendMessage(string text, Color color, ...)`
  - `say(string text, Color color, ...)`
- Обработка сообщений и исполнение команд консоли/админки: `process(SteamPlayer player, string cmd)`.
- Фильтрация мата (`ProfanityFilter.ApplyFilter`) и локальный мут игроков (`isTextChatLocallyMuted`).
- Проведение голосований на исключение игроков (Vote Kick).

**Что можно читать и менять:**
- Статические поля: `welcomeText`, `welcomeColor`, `chatrate`, `voteAllowed`.
- Статические события для плагинов: `onChatted`, `onServerFormattingMessage`, `onServerSendingMessage`, `onCheckPermissions`.
- Методы рассылки: `serverSendMessage`, `say`.

**Неочевидные / полезные фичи:**
- Событие `onServerFormattingMessage` позволяет серверным фреймворкам (RocketMod, OpenMod) изменять префиксы, теги донатеров и структуру сообщения вида `[VIP] %SPEAKER%: Привет!`.
- Событие `onChatted` передает флаг `ref bool isVisible`: если установить его в `false`, сообщение не будет отправлено в чат (так реализуются скрытые чат-команды).
- Поддерживает RichText форматирование цвета и размера шрифта.

**Рекомендуемые методы:**
- Использовать `ChatManager.serverSendMessage` для рассылки оповещений от имени сервера.
- Подписываться на `ChatManager.onChatted` для обработки кастомных текстовых команд.

**Ограничения:**
- Серверные методы рассылки требуют `Provider.isServer`.
