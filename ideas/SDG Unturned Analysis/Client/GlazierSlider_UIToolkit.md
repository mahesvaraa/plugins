### GlazierSlider_UIToolkit

**Кратко:**  
Внутренняя реализация интерактивного слайдера в экспериментальном стеке UI Toolkit (`ISleekSlider`, `Slider`).

**Что хранит:**
- Компоненты верстки:
  - `control: Slider` — стандартный слайдер UI Toolkit (`lowValue = 0f`, `highValue = 1f`).
  - `trackerElement: VisualElement`, `draggerElement: VisualElement` — дорожка и ползунок.
- Свойства: `_orientation`, `_backgroundColor`, `_foregroundColor`.
- Событие: `OnValueChanged: Dragged`.

**Основные возможности:**
- Переключение между горизонтальным и инвертированным вертикальным режимом (`control.inverted = true`).
- Безопасная установка значения: `control.SetValueWithoutNotify(value)`.
- Синхронизация цветов через оттеночный тинт фона.

**Что можно читать и менять:**
- Свойства: `Value`, `Orientation`, `IsInteractable`, `BackgroundColor`, `ForegroundColor`.
- Событие: `OnValueChanged`.

**Неочевидные / полезные фичи:**
- В вертикальном режиме автоматически включает флаг инверсии `control.inverted = true`, чтобы поведение точно соответствовало бэкенду uGUI.

**Рекомендуемые методы:**
- Использовать как пример реализации слайдеров в UI Toolkit.

**Ограничения:**
- Внутренний класс UI Toolkit.
