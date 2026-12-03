### GraphicsSettingsData

**Кратко:**  
Сериализуемая модель данных для сохранения и загрузки всех графических параметров Unturned в файл `Graphics.json`.

**Что хранит:**
- Параметры экрана и FPS:
  - `Resolution: GraphicsSettingsResolution`, `FullscreenMode: FullScreenMode`, `IsVSyncEnabled: bool`.
  - `UserInterfaceScale: float`, `TargetFrameRate: int`, `UnfocusedTargetFrameRate: int`.
- Переключатели эффектов:
  - `IsAmbientOcclusionEnabled`, `IsBloomEnabled`, `IsChromaticAberrationEnabled`, `IsFilmGrainEnabled`.
  - `IsGrassDisplacementEnabled`, `IsWindEnabled`, `IsRagdollsEnabled`, `IsDebrisEnabled`, `IsBlastEnabled`.
  - `IsPuddleEnabled`, `IsGlitterEnabled`, `IsTriplanarMappingEnabled`, `IsSkyboxReflectionEnabled`.
- Дистанции и качества:
  - `FarClipDistance: float`, `EditorFarClipDistance: float`, `DrawDistance: float`, `LandmarkDistance: float`.
  - Перечисления `EGraphicQuality`: `EffectQuality`, `FoliageQuality2`, `SunShaftsQuality`, `LightingQuality`, `WaterQuality`, `TerrainQuality` и др.

**Основные возможности:**
- Хранение полного профиля видео-настроек игрока.
- Конструктор по умолчанию задает сбалансированные безопасные настройки.

**Что можно читать и менять:**
- Все публичные поля данных.

**Неочевидные / полезные фичи:**
- Разделяет дистанции отсечения камеры для игры (`FarClipDistance = 0.333333f`) и для редактора карт (`EditorFarClipDistance = 1f`), обеспечивая максимальную дальность видимости при создании карт.

**Рекомендуемые методы:**
- Использовать как модель сериализации графических параметров.

**Ограничения:**
- Клиентская модель данных.
