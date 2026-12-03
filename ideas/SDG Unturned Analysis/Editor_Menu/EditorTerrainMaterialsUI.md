### EditorTerrainMaterialsUI

**Кратко:**  
Пользовательский интерфейс текстурирования и многослойной раскраски материалов ландшафта (Landscape Splatmap Editor).

**Что хранит:**
- Sleek UI панель: наследует `SleekFullscreenBox`.
- Выбранный материал ландшафта: `selectedMaterialAsset: LandscapeMaterialAsset`.
- Коллекцию ассетов материалов: `searchAssets: List<LandscapeMaterialAsset>`.
- Параметры кисти: `brushRadiusField`, `brushFalloffField`, `brushStrengthField`, `weightTargetField`.
- Процедурные правила авто-нанесения текстур:
  - `useAutoSlopeToggle` — автоматическое текстурирование скал по углам наклона склонов гор.
  - `autoMinAngleBeginField`, `autoMinAngleEndField`, `autoMaxAngleBeginField`, `autoMaxAngleEndField` — диапазон углов нормалей склона.
  - `useAutoFoundationToggle` — авто-подложка гравия/асфальта под фундаментами зданий.
  - `autoRayRadiusField`, `autoRayLengthField`, `autoRayMaskField`.

**Основные возможности:**
- Ручная раскраска текстур грунта, травы, песка, снега и скал по сплатмапу.
- Процедурное наложение текстуры крутых скал на любые крутые обрывы карты с плавным смешиванием по заданным углам.
- Автоматическая заливка земли под поставленными домами без ручной прорисовки каждого фундамента.

**Что можно читать и менять:**
- Методы: `Open()`, `Close()`, `OnUpdate()`.

**Неочевидные / полезные фичи:**
- Функции `useAutoSlope` и `useAutoFoundation` экономят десятки часов ручного труда при создании крупных горных карт.

**Рекомендуемые методы:**
- Использовать для создания фотореалистичных многослойных ландшафтов.

**Ограничения:**
- Внутренний UI редактора карт (internal class).
