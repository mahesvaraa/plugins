### EditorArea

**Кратко:**  
Контроллер пространственной привязки камеры редактора уровней к регионам карты и навигационным границам (Navmesh Bounds).

**Что хранит:**
- Координаты текущего региона карты: `region_x: byte`, `region_y: byte`.
- Индекс текущей навигационной зоны: `bound: byte`.
- Синглтон экземпляра: `instance: EditorArea`.
- Ноду фонового эмбиентного звука: `effectNode: IAmbianceNode`.
- События обновления: `onRegionUpdated`, `onBoundUpdated`, `registered`.

**Основные возможности:**
- Покадровый трекинг перемещения камеры редактора в `Update()`:
  - Вычисление региона через `Regions.tryGetCoordinate` и вызов `onRegionUpdated`.
  - Вычисление навигационной зоны через `LevelNavigation.tryGetBounds` и вызов `onBoundUpdated`.
  - Обновление погодного освещения под позицию зрителя `LevelLighting.UpdateForViewer`.

**Что можно читать и менять:**
- Свойства: `instance`, `region_x`, `region_y`, `bound`, `effectNode`.
- События: `onRegionUpdated`, `onBoundUpdated`, `registered`.

**Неочевидные / полезные фичи:**
- Оповещение `onRegionUpdated` используется редактором для ленивой подгрузки и выгрузки чанков объектов и ландшафта, сохраняя высокий FPS даже на гигантских картах (Insane/Large).

**Рекомендуемые методы:**
- Подписываться на `onRegionUpdated` для отслеживания перемещения камеры картодела.

**Ограничения:**
- Компонент режима редактора карт.
