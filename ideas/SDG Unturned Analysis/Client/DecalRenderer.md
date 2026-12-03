### DecalRenderer

**Кратко:**  
Низкоуровневый графический контроллер отрисовки проекционных декалей через буфер команд Unity (`CommandBuffer`) в отложенном пайплайне (Deferred Shading).

**Что хранит:**
- Буфер команд рендера: `buffer: CommandBuffer` (имя `"Decals"`).
- Меш проектора: `cube: Mesh`.
- Ссылку на камеру: `cam: Camera`.
- Шейдерные идентификаторы фонового амбиентного освещения: `_DecalHackAmbientEquator`, `_DecalHackAmbientSky`, `_DecalHackAmbientGround`.
- Целевые текстуры рендера диффуза: `DIFFUSE` (`GBuffer0`, `CameraTarget`).

**Основные возможности:**
- Внедрение буфера команд в конвейер рендера камеры перед фазой освещения: `CameraEvent.BeforeLighting`.
- Отрисовка всех активных декалей из `DecalSystem.decalsDiffuse` методом `buffer.DrawMesh`.
- Отсечение декалей по дистанции с учетом настройки дальности прорисовки `GraphicsSettings.normalizedDrawDistance` и коэффициента `lodBias`.
- Копирование буфера нормалей `_NormalsCopy` для корректного наложения декалей на наклонные поверхности без искажения света.

**Что можно читать и менять:**
- Поле `cube`.
- Методы жизненного цикла: `OnEnable`, `OnDisable`, `OnPreRender`.

**Неочевидные / полезные фичи:**
- В режиме кинематографической съемки (`GraphicsSettings.WantsCinematicMode`) дистанция прорисовки декалей автоматически расширяется до максимальной дальности отсечения камеры `cam.farClipPlane`.

**Рекомендуемые методы:**
- Автоматически монтируется на основную игровую камеру `MainCamera`.

**Ограничения:**
- Работает только при включенном режиме отложенного освещения (`GraphicsSettings.renderMode == ERenderMode.DEFERRED`).
