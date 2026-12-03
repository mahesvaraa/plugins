### GlazierStringField_IMGUI

**Кратко:**  
Внутренняя реализация интерактивного текстового поля ввода в устаревшей подсистеме IMGUI (`ISleekField`).

**Что хранит:**
- Параметры поля ввода:
  - `Text: string`, `PlaceholderText: string`.
  - `IsPasswordField: bool` — маскирование пароля символом `'*'`.
  - `IsMultiline: bool` — поддержка переноса строк.
  - `MaxLength: int = 100` — лимит символов.
  - `controlName: string` — идентификатор фокуса GUI.
- События:
  - `OnTextChanged: Typed` — ввод каждого символа.
  - `OnTextSubmitted: Entered` — нажатие Enter/KeypadEnter.
  - `OnTextEscaped: Escaped` — нажатие клавиши Escape.

**Основные возможности:**
- Отрисовка полей обычного текста и пароля:
  - `GlazierUtils_IMGUI.DrawTextInputField`
  - `GlazierUtils_IMGUI.DrawPasswordField`
- Программное управление фокусом: `FocusControl()` и `ClearFocus()`.

**Что можно читать и менять:**
- Свойства: `Text`, `PlaceholderText`, `IsPasswordField`, `IsMultiline`, `MaxLength`, `IsClickable`, цвета и шрифты.
- Подписка на события `OnTextChanged`, `OnTextSubmitted`, `OnTextEscaped`.

**Неочевидные / полезные фичи:**
- Автоматически отменяет подтверждение ввода по Enter, если включен многострочный режим `IsMultiline`, позволяя вставлять переносы строк.

**Рекомендуемые методы:**
- Использовать как пример обработки текстовых контролов в IMGUI.

**Ограничения:**
- Внутренний класс IMGUI.
