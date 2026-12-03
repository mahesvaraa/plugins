### EditorDashboardUI

**Кратко:**  
Главная верхняя панель инструментов встроенного редактора карт Unturned. Управляет переключением между четырьмя ключевыми разделами картостроения.

**Что хранит:**
- Sleek UI контейнер: `container: SleekFullscreenBox`.
- Локализацию: `localization: Local` (`/Editor/EditorDashboard.dat`).
- Кнопки разделов:
  - `terrainButton` — раздел "Ландшафт" (`EditorTerrainUI`).
  - `environmentButton` — раздел "Окружение" (`EditorEnvironmentUI`).
  - `spawnsButton` — раздел "Спавны" (`EditorSpawnsUI`).
  - `levelButton` — раздел "Уровень" (`EditorLevelUI`).
- Ссылки на дочерние контроллеры меню: `terrainMenu`, `environmentUI`, `levelUI`.

**Основные возможности:**
- Инициализация глобального UI редактора и монтирование панели паузы `EditorPauseUI`.
- Взаимное переключение разделов: открытие выбранной вкладки и закрытие остальных (`onClickedTerrainButton`, `onClickedEnvironmentButton`, `onClickedSpawnsButton`, `onClickedLevelButton`).
- Освобождение ресурсов при закрытии `OnDestroy()`.

**Что можно читать и менять:**
- Статические поля: `localization`.
- Экземплярные контроллеры: `terrainMenu`, `environmentUI`, `levelUI`.
- Конструктор `EditorDashboardUI()`.

**Неочевидные / полезные фичи:**
- Кнопки занимают ровно по 25% ширины экрана каждая, формируя удобную верхнюю панель быстрого доступа.

**Рекомендуемые методы:**
- Использовать как верхнеуровневый координатор пользовательского интерфейса редактора карт.

**Ограничения:**
- Клиентский UI редактора карт.
