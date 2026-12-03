### CommandWindow

**Кратко:**  
Центральный серверный класс терминального окна и подсистемы ввода-вывода выделенного сервера Unturned. Отвечает за маршрутизацию логов, фильтрацию категорий, заголовок окна и связь с обработчиками ввода `ICommandInputOutput`.

**Что хранит:**
- Статические события: `onCommandWindowInputted`, `onCommandWindowOutputted`.
- Флаги командной строки:
  - `shouldCreateDefaultConsole` (`-NoDefaultConsole`): отключение стандартного обработчика для плагинов.
  - `shouldCreateLegacyConsole` (`-LegacyConsole`): включение старой блокирующей консоли в потоке игры.
- Флаги фильтрации логирования:
  - `shouldLogChat: bool`
  - `shouldLogJoinLeave: bool`
  - `shouldLogDeaths: bool`
  - `shouldLogAnticheat: bool`
- Заголовок окна консоли: `title: string` и событие изменения: `onTitleChanged`.
- Список обработчиков ввода-вывода: `ioHandlers: List<ICommandInputOutput>`.

**Основные возможности:**
- Методы централизованного логирования с форматированием:
  - `Log(object text)` / `LogFormat(...)`: информационные белые сообщения.
  - `LogWarning(object text)`: предупреждения желтого цвета.
  - `LogError(object text)`: ошибки красного цвета.
- Поддержка кастомных обработчиков ввода/вывода через интерфейс `ICommandInputOutput` (`registerIOHandler`, `deregisterIOHandler`).
- Потокобезопасная маршрутизация сообщений между игровым движком Unity и фоновыми потоками консоли.

**Что можно читать и менять:**
- Статические методы: `Log`, `LogWarning`, `LogError`.
- Свойства: `title`, `shouldLogChat`, `shouldLogJoinLeave`, `shouldLogDeaths`, `shouldLogAnticheat`.
- События: `onTitleChanged`, `onCommandWindowInputted`, `onCommandWindowOutputted`.

**Неочевидные / полезные фичи:**
- Защищен флагом `insideExplicitLogging` от бесконечной рекурсии при логировании внутри самих логгеров.
- Флаг `-NoDefaultConsole` позволяет серверным фреймворкам (например, OpenMod или RocketMod) полностью заменять системную консоль собственной интерактивной оболочкой с цветной подсветкой.

**Рекомендуемые методы:**
- Использовать `CommandWindow.Log` / `LogError` для вывода служебных сообщений сервера и плагинов.

**Ограничения:**
- Серверный терминальный менеджер.
