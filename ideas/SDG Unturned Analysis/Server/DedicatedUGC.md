### DedicatedUGC

**Кратко:**  
Центральная серверная подсистема загрузки, проверки ограничений, кэширования и монтирования модификаций и карт из мастерской Steam Workshop (`SteamGameServerUGC`).

**Что хранит:**
- Список установленного контента: `ugc: List<SteamContent>`.
- Очереди обработки модов: `itemsToQuery: Queue<PublishedFileId_t>`, `itemsToDownload: Queue<PublishedFileId_t>`.
- Событие завершения монтирования ассетов: `installed: DedicatedUGCInstalledHandler`.
- Максимальное число повторов запросов к Steam: `maxQueryRetries`.

**Основные возможности:**
- **Инициализация (`initialize`):**
  - Создание рабочей директории сервера `ServerSavedata.directory + "/Workshop/Steam"`.
  - Инициализация UGC депо: `SteamGameServerUGC.BInitWorkshopForGameServer`.
- **Запрос метаданных (`submitQuery`):**
  - Пакетный запрос деталей предметов через `SteamGameServerUGC.CreateQueryUGCDetailsRequest`.
  - Запрос вложенных дочерних предметов (`SetReturnChildren`), автоматическое раскрытие коллекций Steam.
- **Проверка ограничений безопасности (`testDownloadRestrictions`):**
  - Проверка IP-вайтлистов и блэклистов создателей модов (`NotWhitelisted`, `Blacklisted`, `Banned`, `PrivateVisibility`).
- **Установка и монтирование (`installDownloadedItem`):**
  - Определение типа контента через `WorkshopTool.detectUGCMetaType`.
  - Монтирование мастер-бандлов и регистрация локаций ассетов: `Assets.RequestAddSearchLocation`.
  - Загрузка карт мастерской: `WorkshopTool.loadMapBundlesAndContent`.
  - Регистрация версий модов на сервере: `Provider.registerServerUsingWorkshopFileId`.
- **Оффлайн и кэш:**
  - Установка из локального кэша без запросов к Steam: `installItemsToQueryFromCache`.

**Что можно читать и менять:**
- Свойство: `ugc: List<SteamContent>`.
- Событие: `installed`.
- Методы: `registerItemInstallation(ulong id)`, `beginInstallingItems(bool onlyFromCache)`.

**Неочевидные / полезные фичи:**
- Поддерживает проверку зависимостей коллекций и исключение игнорируемых дочерних ID (`WorkshopDownloadConfig.Ignore_Children_File_IDs`).
- По завершении монтирования всех модов автоматически линкует спавн-листы (`Assets.linkSpawns()`) и валидирует мастер-бандлы (`Assets.initializeMasterBundleValidation()`).

**Рекомендуемые методы:**
- Использовать для программной регистрации модов перед стартом сервера.

**Ограничения:**
- Выполняется строго на выделенном сервере (`Dedicator.IsDedicatedServer`).
