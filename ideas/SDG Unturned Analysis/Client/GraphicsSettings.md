### GraphicsSettings

**Кратко:**  
Центральный статический класс управления видеорежимами, качеством графики, шейдерами, лимитами частоты кадров (FPS) и дистанциями отрисовки объектов в Unturned.

**Что хранит:**
- Параметры экрана и FPS:
  - `resolution: GraphicsSettingsResolution`, `fullscreenMode: FullScreenMode`, `buffer: bool` (VSync).
  - `UseTargetFrameRate: bool`, `TargetFrameRate: int`, `UseUnfocusedTargetFrameRate: bool`, `UnfocusedTargetFrameRate: int`.
  - `userInterfaceScale: float` — глобальный масштаб Sleek UI (с поддержкой переопределения через консольный флаг `-ui_scale`).
- Настройки качества рендеринга:
  - `effectQuality`, `foliageQuality`, `sunShaftsQuality`, `lightingQuality`, `waterQuality`, `scopeQuality`, `outlineQuality`, `terrainQuality`.
  - `anisotropicFilteringMode`, `antiAliasingType`, `renderMode` (Forward / Deferred).
- Дистанции и куллинг:
  - `NormalizedFarClipDistance: float`, `normalizedDrawDistance: float`, `normalizedLandmarkDrawDistance: float`.
  - `sqrVehicleCullDistanceWithMargin: float` — квадрат дистанции куллинга транспорта.
  - Послойные дистанции куллинга: `MainCamera.instance.layerCullDistances: float[32]`.
- Событие:
  - `graphicsSettingsApplied: GraphicsSettingsApplied`.

**Основные возможности:**
- Применение настроек `apply(string reason)`:
  - Настройка теней солнца `LevelLighting.sun.shadowNormalBias` и переключение общего уровня `QualitySettings.SetQualityLevel`.
  - Конфигурация дистанций видимости по слоям (32 слоя Unity) и дистанций стриминга дорог, деревьев и объектов карты.
  - Переключение шейдерных директив движка: `"WATER_EDGEBLEND_ON"`, `"GRASS_WIND_ON"`, `"GRASS_DISPLACEMENT_ON"`, `"TRIPLANAR_MAPPING_ON"`.
  - Конфигурация шейдеров контурной подсветки `HighlightingRenderer` и лучей солнца `SunShaftsCs`.
- Управление частотой кадров `ApplyVSyncAndTargetFrameRate()`:
  - Автоматическое снижение FPS при сворачивании игры или потере фокуса окна (`Application.focusChanged`).
- Сохранение и загрузка настроек: `save()` и `load()` из файла `Graphics.json`.

**Что можно читать и менять:**
- Статические свойства качества, разрешения, VSync и лимитов кадров.
- Методы: `apply(reason)`, `applyResolution()`, `save()`, `load()`, `restoreDefaults()`.
- Подписка на событие `graphicsSettingsApplied`.

**Неочевидные / полезные фичи:**
- Поддерживает специальный консольный флаг `-Cinematic`, при котором дистанция прорисовки деревьев и ландшафта расширяется до 8192 метров (`terrainBasemapDistance`), а `QualitySettings.lodBias` взлетает до 1024f, отключая упрощение моделей.

**Рекомендуемые методы:**
- Использовать для программного управления графикой и подписки на смену разрешения.

**Ограничения:**
- Клиентский менеджер графики.
