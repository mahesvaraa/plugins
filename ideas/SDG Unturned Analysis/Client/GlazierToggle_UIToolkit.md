### GlazierToggle_UIToolkit

**Кратко:**  
Внутренняя реализация переключателя Toggle в экспериментальном стеке UI Toolkit (`ISleekToggle`, `Toggle`).

**Что хранит:**
- Узлы интерфейса:
  - `control: Toggle` — стандартный переключатель UI Toolkit.
  - `backgroundElement: VisualElement` — узел `"unity-toggle__input"`.
  - `checkmarkElement: VisualElement` — узел галочки `"unity-checkmark"`.
- Свойства: `Value`, `TooltipText`, цвета `_backgroundColor`, `_foregroundColor`.
- Событие: `OnValueChanged: Toggled`.

**Основные возможности:**
- Установка значения без вызова событий: `control.SetValueWithoutNotify(value)`.
- Синхронизация цветов фоновой подложки и галочки через стили `unityBackgroundImageTintColor`.

**Что можно читать и менять:**
- Свойства: `Value`, `TooltipText`, `IsInteractable`, `BackgroundColor`, `ForegroundColor`.
- Событие: `OnValueChanged`.

**Неочевидные / полезные фичи:**
- Обеспечивает точное соответствие дефолтного размера 40x40 пикселей спецификации Sleek UI.

**Рекомендуемые методы:**
- Использовать как пример чекбокса в UI Toolkit.

**Ограничения:**
- Внутренний класс UI Toolkit.
