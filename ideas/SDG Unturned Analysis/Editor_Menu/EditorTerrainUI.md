### EditorTerrainUI

**Кратко:**  
Координатор меню вкладки "Ландшафт" (Terrain) в панели инструментов редактора карт.

**Что хранит:**
- Sleek UI контейнер: `container: SleekFullscreenBox`.
- Ссылки на дочерние интерфейсы ландшафта:
  - `heightV2: EditorTerrainHeightUI` — скульптинг высот.
  - `materialsV2: EditorTerrainMaterialsUI` — раскраска текстур.
  - `detailsV2: EditorTerrainDetailsUI` — листва и растительность.
  - `tiles: EditorTerrainTilesUI` — тайлы и слои.

**Основные возможности:**
- Открытие и закрытие меню раздела ландшафта (`open()`, `close()`).
- Переключение вкладок: `GoToHeightsTab()`, `GoToMaterialsTab()`, `GoToFoliageTab()`, `GoToTilesTab()`.

**Что можно читать и менять:**
- Экземплярные методы: `open()`, `close()`, `GoToHeightsTab()`, `GoToMaterialsTab()`, `GoToFoliageTab()`.
- Статическое свойство: `active: bool`.

**Неочевидные / полезные фичи:**
- Обеспечивает корректное переключение активных инструментов Devkit (`TerrainEditor.EDevkitLandscapeToolMode`) при переходе между высотами, материалами и листвой.

**Рекомендуемые методы:**
- Использовать как верхнеуровневый переключатель редактора ландшафта.

**Ограничения:**
- Клиентский UI редактора карт.
