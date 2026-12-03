### ClientTextChatMessenger

**Кратко:**  
Unity-компонент отправки текстовых сообщений или команд в чат от лица клиента через события Unity Events (триггеры карты, интерактивные кнопки, катсцены, квестовые зоны).

**Что хранит:**
- Текст сообщения по умолчанию: `DefaultText: string`.
- Канал отправки: `Channel: EChannel` (`Global` или `Local`).

**Основные возможности:**
- Отправка произвольного текстового сообщения от лица игрока: `SendTextChatMessage(string text)`.
- Отправка текста по умолчанию: `SendDefaultTextChatMessage()`.
- Вызов метода `ChatManager.clientSendMessage_UnityEvent` с выбранным каналом (`EChatMode.GLOBAL` или `EChatMode.LOCAL`).

**Что можно читать и менять:**
- Поля инспектора: `DefaultText`, `Channel`.
- Методы: `SendTextChatMessage(text)`, `SendDefaultTextChatMessage()`.

**Неочевидные / полезные фичи:**
- Позволяет левел-дизайнерам через события кнопки (например, `UnityEvent.AddListener`) заставлять вошедшего игрока автоматически отправить чат-команду (например, `/quest accept` или `/kit start`), если на сервере разрешены команды от Unity Events (`Provider.configData.UnityEvents.Allow_Client_Commands`).

**Рекомендуемые методы:**
- Использовать в префабах интерактивных кнопок и триггеров на кастомных картах.

**Ограничения:**
- Не выполняется на выделенном сервере (`!Dedicator.IsDedicatedServer`), так как инициируется клиентом игрока.
