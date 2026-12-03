### GlazierStringField_uGUI

**Кратко:**  
Основная реализация интерактивных полей ввода текста в современном интерфейсе Unturned (чат, строка командной консоли, ввод паролей серверов, поиск в инвентаре) на базе uGUI (`ISleekField`, `TMP_InputField`).

**Что хранит:**
- Компоненты Unity:
  - `fieldComponent: TMP_InputField` — контроллер ввода TextMeshPro.
  - `textComponent: TextMeshProUGUI` — отображение введенного текста.
  - `placeholderComponent: TextMeshProUGUI` — текст-подсказка плейсхолдера.
  - `imageComponent: Image` — подложка рамки поля ввода (`9-sliced`).
  - `RectMask2D` — маска обрезки текста во вьюпорте.
- События:
  - `OnTextChanged: Typed`, `OnTextSubmitted: Entered`, `OnTextEscaped: Escaped`.

**Основные возможности:**
- Полноценная поддержка паролей (`TMP_InputField.ContentType.Password`) с заменой на символ `'*'`.
- Ограничение длины строки: свойство `MaxLength` транслируется в `characterLimit`.
- Настройка внешнего вида каретки: ширина 2px, цвет `caretColor` берется из настроек `OptionsSettings.foregroundColor`, а цвет выделения — полупрозрачный (альфа 0.5f).
- Программное управление фокусом клавиатуры: `FocusControl()` (`ActivateInputField`) и `ClearFocus()` (`DeactivateInputField`).

**Что можно читать и менять:**
- Свойства: `Text`, `PlaceholderText`, `IsPasswordField`, `IsMultiline`, `MaxLength`, `IsClickable`, цвета и шрифты.
- Подписка на события ввода и подтверждения.

**Неочевидные / полезные фичи:**
- Установка текста программно через `SetTextWithoutNotify(value)` исключает бесконечные рекурсивные циклы вызова события `OnTextChanged`.

**Рекомендуемые методы:**
- Использовать как главное поле ввода строк в модах и интерфейсах Unturned.

**Ограничения:**
- Внутренний класс uGUI (internal class).
