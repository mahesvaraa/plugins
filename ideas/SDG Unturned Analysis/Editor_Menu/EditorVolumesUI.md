### EditorVolumesUI

**Кратко:**  
Пользовательский интерфейс разметки, трансформации и настройки объемных 3D-триггеров карты (Volumes Editor: зоны воды, радиации, арены, отсечения видимости Culling Volumes).

**Что хранит:**
- Sleek UI панель: наследует `SleekFullscreenBox`.
- Инструмент редактирования объемов: `tool: VolumesEditor`.
- Выделенный объект объема: `focusedGameObject: GameObject`.
- Параметры сетки и гизмо: `snapTransformField`, `snapRotationField`, `transformButton`, `rotateButton`, `scaleButton`, `coordinateButton`.
- Выбор типа объема: `typeScrollView`, `volumeButtons: VolumeTypeButton[]`.
- Параметры отсечения геометрии (Culling):
  - `previewCullingToggle` — включение предпросмотра скрытия комнат за стенами.
  - `refreshCullingVolumesButton` — перерасчет порталов видимости.
  - `enableNoLightingPreviewToggle`, `enableUnderwaterEffectsToggle`, `enableWaterSurfaceToggle`.
  - Флаг предпросмотра: `EditorWantsToPreviewCulling: bool`.

**Основные возможности:**
- Размещение и масштабирование ограничивающих параллелепипедов (Bounding Volumes) в пространстве карты.
- Разметка зон воды (`WaterVolume`), безопасных зон (`SafezoneVolume`), зон заражения (`DeadzoneVolume`) и арены (`ArenaVolume`).
- Настройка комнат окклюзии (`CullingVolume`) для оптимизации FPS: предпросмотр скрытия невидимых объектов изнутри зданий в реальном времени.

**Что можно читать и менять:**
- Внутреннее статическое поле: `EditorWantsToPreviewCulling`.
- Методы: `Open()`, `Close()`.

**Неочевидные / полезные фичи:**
- Режим `previewCullingToggle` позволяет картоделу прямо во время полета камеры видеть, какие именно декорации и стены отсекаются в комнате, помогая устранять артефакты "проваливающихся сквозь стены" объектов.

**Рекомендуемые методы:**
- Использовать при разметке всех триггерных объемов и зон оптимизации на карте.

**Ограничения:**
- Внутренний UI редактора карт (internal class).
