### GlazierStringField_UIToolkit

**Кратко:**  
Внутренняя реализация строкового поля ввода в экспериментальном стеке UI Toolkit (`ISleekField`, `TextField`).

**Что хранит:**
- Узлы интерфейса:
  - `control: TextField` — компонент ввода.
  - `placeholderLabel: Label` — плейсхолдер подсказки.
  - `inputElement: VisualElement` — внутренняя текстовая область контрола.
- События: `OnTextChanged`, `OnTextSubmitted`, `OnTextEscaped`.

**Основные возможности:**
- Поддержка маскирования пароля `control.isPasswordField`.
- Автоматическое скрытие плейсхолдера: `placeholderLabel.visible = string.IsNullOrEmpty(control.text)`.
- Перехват клавиш `Escape` (сброс фокуса `Blur()` и вызов `OnTextEscaped`) и `Enter` (вызов `OnSubmitted`).

**Что можно читать и менять:**
- Свойства: `Text`, `PlaceholderText`, `IsPasswordField`, `IsMultiline`, `MaxLength`.
- События: `OnTextChanged`, `OnTextSubmitted`, `OnTextEscaped`.

**Неочевидные / полезные фичи:**
- Управление фокусом осуществляется через вызовы `Focus()` и `Blur()` диспетчера фокуса UI Toolkit.

**Рекомендуемые методы:**
- Использовать как пример реализации текстовых полей ввода в UI Toolkit.

**Ограничения:**
- Внутренний класс UI Toolkit.
