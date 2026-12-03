### ConsoleInputOutputBase

**Кратко:**  
Базовый класс терминальной подсистемы ввода-вывода выделенного сервера Unturned. Отвечает за инициализацию потоков ввода-вывода, перехват сигналов завершения (SIGINT/Ctrl-C) и безопасный graceful shutdown.

**Что хранит:**
- Флаги командной строки перенаправления:
  - `defaultShouldRedirectInput` (`-NoRedirectConsoleInput`)
  - `defaultShouldRedirectOutput` (`-NoRedirectConsoleOutput`)
  - `defaultShouldProxyRedirectedOutput` (`-ProxyRedirectedConsoleOutput`)
- Атомарный индикатор запроса прерывания: `wantsToTerminate: int`.
- Флаг активной обработки завершения: `isTerminating: bool`.
- Желаемый заголовок окна: `desiredTitle: string`.
- Экземпляры редиректоров: `inputRedirector: ConsoleInputRedirector`, `outputRedirector: ConsoleOutputRedirector`.
- Событие подтверждения ввода команды: `inputCommitted: CommandInputHandler`.

**Основные возможности:**
- Инициализация терминала: установка UTF-8 кодировки вывода (`OutputEncoding = new UTF8Encoding(false)`), привязка к заголовку окна и подписка на `Console.CancelKeyPress`.
- Перехват Ctrl-C / Ctrl-Break (`handleCancelEvent`): отмена мгновенного аварийного завершения ОС (`args.Cancel = true`) и атомарная установка `wantsToTerminate = 1` через `Interlocked.Exchange`.
- Обработка остановки в главном потоке (`update` -> `handleTermination`): инициирование штатного сохранения и выключения сервера `Provider.shutdown()`.
- Форматированный вывод текста в консоль с цветовым разделением: `outputInformation` (серый), `outputWarning` (желтый), `outputError` (красный).

**Что можно читать и менять:**
- Поля настроек: `shouldRedirectInput`, `shouldRedirectOutput`, `shouldProxyRedirectedOutput`.
- Методы: `initialize`, `shutdown`, `update`, `outputInformation`, `outputWarning`, `outputError`.
- Событие: `inputCommitted`.

**Неочевидные / полезные фичи:**
- Защищает базу данных сервера от порчи при нажатии Ctrl-C или закрытии терминала в Linux/Docker: ОС не убивает процесс моментально, а дает серверу корректно сохранить всех игроков и транспорт перед выходом.

**Рекомендуемые методы:**
- Базовый класс для реализации кастомных консольных оболочек сервера.

**Ограничения:**
- Работает на выделенном сервере.
