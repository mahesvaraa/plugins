### GlazierSlider_IMGUI

**Кратко:**  
Внутренний интерактивный ползунок-слайдер в легаси-интерфейсе IMGUI (`ISleekSlider`).

**Что хранит:**
- Поля:
  - `_state: float` — нормализованное значение слайдера от 0 до 1.
  - `scroll: float` — внутреннее положение с учетом размера ползунка.
  - `Orientation: ESleekOrientation` — вертикальная или горизонтальная ориентация.
  - `IsInteractable: bool` — доступность для перетаскивания.
- События:
  - `OnValueChanged: Dragged` — вызывается при перемещении ползунка пользователем.

**Основные возможности:**
- Отрисовка слайдера через `GlazierUtils_IMGUI.drawSlider(drawRect, Orientation, scroll, 0.25f, BackgroundColor)`.
- Нормализация значения к диапазону `[0..1]`.

**Что можно читать и менять:**
- Свойства: `Value`, `Orientation`, `IsInteractable`, `BackgroundColor`, `ForegroundColor`.
- Событие: `OnValueChanged`.

**Неочевидные / полезные фичи:**
- Размер ручки ползунка жестко зафиксирован на 25% от длины трека (`NormalizedHandleSize = 0.25f`).

**Рекомендуемые методы:**
- Использовать как пример реализации слайдеров в IMGUI.

**Ограничения:**
- Внутренний класс IMGUI.
