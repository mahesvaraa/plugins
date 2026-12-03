### GlazierScrollView_IMGUI

**Кратко:**  
Внутренний контейнер с прокруткой содержимого (ScrollView) в устаревшем интерфейсе IMGUI (`ISleekScrollView`).

**Что хранит:**
- Параметры области прокрутки:
  - `state: Vector2` — текущая позиция скролла в пикселях.
  - `drawRect: Rect`, `contentRect: Rect`, `viewRect: Rect` — геометрия видимой области и виртуального холста.
  - `ContentSizeOffset: Vector2`, `ContentScaleFactor: float`.
  - `ScaleContentToWidth: bool`, `ScaleContentToHeight: bool`.
  - `ReduceWidthWhenScrollbarVisible: bool = true`.
  - `HandleScrollWheel: bool = true` — прокрутка колесиком мыши.
- События:
  - `OnNormalizedValueChanged: Action<Vector2>` — изменение нормализованной позиции от 0 до 1.

**Основные возможности:**
- Отрисовка скролла через `GUI.BeginScrollView` / `GUI.EndScrollView`.
- Быстрая прокрутка в начало и конец: `ScrollToTop()`, `ScrollToBottom()`.
- Автоматический учет полосы прокрутки (отступ 30px) при вычислении ширины холста.

**Что можно читать и менять:**
- Свойства: `NormalizedVerticalPosition`, `NormalizedStateCenter`, `ContentSizeOffset`, `BackgroundColor`, `ForegroundColor`.
- События: `OnNormalizedValueChanged`.

**Неочевидные / полезные фичи:**
- Корректно трансформирует экранные координаты мыши для всех вложенных дочерних элементов с учетом текущего смещения скролла `state`.

**Рекомендуемые методы:**
- Использовать как пример реализации прокрутки холстов в IMGUI.

**Ограничения:**
- Внутренний класс IMGUI.
