### GlazierButton_IMGUI

**Кратко:**  
Внутренняя реализация интерактивной кнопки в устаревшем графическом стеке IMGUI (`ISleekButton`, `ISleekLabel`, `ISleekWithTooltip`).

**Что хранит:**
- Поля:
  - `IsClickable: bool = true` — доступность кнопки для нажатия (`GUI.enabled`).
  - `IsRaycastTarget: bool = true` — обрабатывать ли клики мыши или рисовать как пассивную плашку.
  - `BackgroundColor: SleekColor` — цвет фона кнопки.
- События:
  - `OnClicked: ClickedButton` — клик левой кнопкой мыши (ЛКМ).
  - `OnRightClicked: ClickedButton` — клик правой кнопкой мыши (ПКМ).

**Основные возможности:**
- Отрисовка кнопки и перехват кликов:
  `GlazierUtils_IMGUI.drawButton(drawRect, BackgroundColor)`
  - Проверяет `Event.current.button == 0` (ЛКМ) и `Event.current.button == 1` (ПКМ).
- Отрисовка центрированного текста поверх кнопки: `GlazierUtils_IMGUI.drawLabel(...)`.

**Что можно читать и менять:**
- Свойства: `Text`, `IsClickable`, `BackgroundColor`, `IsRaycastTarget`.
- Подписка на события: `button.OnClicked += handler`, `button.OnRightClicked += handler`.

**Неочевидные / полезные фичи:**
- Если `IsRaycastTarget == false`, кнопка автоматически очищает всплывающую подсказку `content.tooltip = null` и рисуется как обычный декоративный бокс.

**Рекомендуемые методы:**
- Использовать как пример обработки ПКМ в интерфейсе IMGUI.

**Ограничения:**
- Внутренний класс IMGUI.
