### GlazierButton_UIToolkit

**Кратко:**  
Внутренняя реализация кнопки в экспериментальном движке UI Toolkit (`ISleekButton`, `ISleekLabel`, `ISleekWithTooltip`).

**Что хранит:**
- Узлы интерфейса:
  - `buttonElement: VisualElement` — узел кнопки с классом `unturned-button`.
  - `clickable: Clickable` — манипулятор кликов UI Toolkit.
  - `labelElement: Label` — текстовая надпись.
- События:
  - `OnClicked: ClickedButton`, `OnRightClicked: ClickedButton`.

**Основные возможности:**
- Обработка кликов через манипулятор `OnClickedWithEventInfo`:
  - Кнопка мыши `button == 0` вызывает `OnClicked`.
  - Кнопка мыши `button == 1` вызывает `OnRightClicked`.
- Управление интерактивностью: `buttonElement.SetEnabled(IsClickable)`.
- Синхронизация цветов и теней шрифта.

**Что можно читать и менять:**
- Свойства: `Text`, `TooltipText`, `IsClickable`, `BackgroundColor`, `TextColor`.
- События: `OnClicked`, `OnRightClicked`.

**Неочевидные / полезные фичи:**
- Использует хелпер `GlazierUtils_UIToolkit.AddClickableActivators` для регистрации стандартных триггеров нажатия клавиш.

**Рекомендуемые методы:**
- Использовать как пример реализации кнопок в UI Toolkit.

**Ограничения:**
- Внутренний класс UI Toolkit.
