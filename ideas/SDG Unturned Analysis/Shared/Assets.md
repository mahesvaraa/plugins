### Assets

**Кратко:**  
Центральный статический менеджер всех ассетов Unturned. Отвечает за многопоточную загрузку `.dat`/`.asset` файлов, мастер-бандлов Unity, сопоставление по GUID и 16-битным ID, серверную проверку целостности (античит/валидация файлов клиентов) и разрешение редиректов.

**Что хранит:**
- Статический экземпляр синглтона (`instance`).
- Таблицы маппинга ассетов по умолчанию (`defaultAssetMapping`) и текущего сервера (`currentAssetMapping`):
  - Словарь по 128-битным GUID (`assetDictionary: Dictionary<Guid, Asset>`).
  - Устаревшие таблицы по 16-битным ID (`legacyAssetsTable: Dictionary<EAssetType, Dictionary<ushort, Asset>>`).
  - Линейный список всех ассетов (`assetList`).
- Реестры системных типов ассетов (`assetTypes`) и предметов использования (`useableTypes`).
- Статистику загрузки (`loadingStats`: `AssetLoadingStats`).
- Флаги командной строки: `-SkipAssets`, `-NoDeferAssets`, `-ValidateAssets`, `-ParseAssetMetadata`, `-ResaveAssets`.
- Список накопленных ошибок загрузки (`errors: List<string>`).
- Многопоточный воркер парсинга (`worker`: `AssetsWorker`).
- Событие завершения обновления ассетов (`onAssetsRefreshed`).

**Основные возможности:**
- Поиск ассета любого типа по GUID: `Assets.find<T>(Guid)` или `Assets.find<T>(AssetReference<T>)`.
- Поиск по 16-битному Legacy ID и категории: `Assets.find(EAssetType, ushort)`.
- Поиск эффектов с автоматическим фоллбэком: `FindEffectAssetByGuidOrLegacyId(Guid, ushort)`.
- Загрузка ресурсов из мастер-бандлов по ссылке на контент: `Assets.load<T>(ContentReference<T>)`.
- Серверная валидация клиентских файлов: отправка RPC на кик при несовпадении хеша файла (`SendKickForHashMismatch`) или отсутствии GUID (`SendKickForInvalidGuid`).
- Разрешение цепочек редиректов ассетов (`RedirectorAsset`) с защитой от бесконечных циклов (лимит 32 перехода).
- Логирование форматированных ошибок ассетов (`ReportError(IAssetErrorContext, ...)`).

**Что можно читать и менять:**
- Поиск: `Assets.find(...)`, `Assets.find<T>(...)`, `Assets.Find_UseDefaultAssetMapping(...)`.
- Коллекции: `Assets.assetTypes`, `Assets.useableTypes`, `Assets.getReportedErrorsList()`.
- Флаги состояния: `Assets.isLoading`, `Assets.hasLoadedUgc`, `Assets.shouldDeferLoadingAssets`.
- События: подписка на `Assets.onAssetsRefreshed`.

**Неочевидные / полезные фичи:**
- В сетевой игре клиент использует `currentAssetMapping`, изолирующий ассеты конкретного сервера от локальных одиночных модов, что исключает рассинхронизацию.
- Сервер сверяет SHA-1 хеши файлов — при расхождении вызывается `SendKickForHashMismatch`, отключающий читера или игрока с устаревшим модом с подробным указанием имени несовпадающего файла.
- Поддерживает флаг `-SkipAssets` для мгновенного перезапуска тестовых серверов плагинов без траты времени на парсинг тысяч моделей.

**Рекомендуемые методы:**
- Искать ассеты по GUID: `Assets.find<ItemAsset>(guid)` или через `reference.Find()`.
- Для звуков, эффектов и префабов использовать `Assets.load<GameObject>(contentRef)`.
- Для валидации эффектов модов использовать `Assets.FindEffectAssetByGuidOrLegacyId(...)`.

**Ограничения:**
- Поиск по `ushort ID` устарел и не должен использоваться для новых предметов и модов.
- Изменение словарей ассетов во время активного сканирования/загрузки потоками воркера не потокобезопасно.
