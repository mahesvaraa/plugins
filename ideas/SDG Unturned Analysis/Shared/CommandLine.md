### CommandLine

**Кратко:**  
Центральный статический класс извлечения и анализа аргументов командной строки при запуске клиента и выделенного сервера Unturned.

**Что хранит:**
- Делегат получения дополнительных команд: `onGetCommands: GetCommands`.
- Переопределенную строку запуска (включая аргументы Steam Launch Options): `commandLineOverride: string`.

**Основные возможности:**
- Получение полной строки аргументов запуска: `Get()`.
- Извлечение параметров подключения к серверу: `TryGetSteamConnect(string line, out uint ip, out ushort queryPort, out string pass, out CSteamID serverCode)`.
- Извлечение ID лобби Steam: `tryGetLobby(string line, out ulong lobby)`.
- Извлечение локализации игры: `tryGetLanguage(out string local, out string path)`.
- Универсальный поиск значений ключей вида `-Key=Value` или `+Key=Value`: `TryParseValue(string key, out string value)`.
- Проверка наличия флага: `HasFlag(string flag)`.

**Что можно читать и менять:**
- Статический метод `Get()`, события `onGetCommands`.
- Методы разбора: `TryGetSteamConnect`, `tryGetLobby`, `TryParseValue`, `HasFlag`.

**Неочевидные / полезные фичи:**
- Поддерживает интеграцию с параметрами Steam Rich Presence (`SteamApps.GetLaunchCommandLine`), позволяя друзьям подключаться напрямую по коду сервера (`serverCode`) без раскрытия IP-адреса.
- Корректно разделяет Query Port и Game Port, поддерживая формат `steam://connect/ip:queryPort`.

**Рекомендуемые методы:**
- Использовать `CommandLine.TryParseValue` для чтения кастомных параметров запуска модов и серверных скриптов.

**Ограничения:**
- Аргументы Steam становятся доступны только после полной инициализации Steam API.
