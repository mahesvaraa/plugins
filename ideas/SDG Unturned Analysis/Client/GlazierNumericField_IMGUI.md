### GlazierNumericField_IMGUI

**Кратко:**  
Абстрактный базовый класс числовых полей ввода в устаревшей подсистеме IMGUI (`ISleekNumericField`, `ISleekWithTooltip`).

**Что хранит:**
- Внутренние поля:
  - `text: string` — текущее строковое представление числа.
  - `controlName: string` — уникальное имя контрола Unity GUI для отслеживания фокуса.
  - `fontStyle: FontStyle`, `fontAlignment: TextAnchor`, `fontSizeInt: int`.
  - Цвета: `TextColor`, `BackgroundColor`, флаг `IsClickable`.

**Основные возможности:**
- Отрисовка текстового поля ввода через `GlazierUtils_IMGUI.drawField(...)`.
- Обработка горячих клавиш клавиатуры при активном фокусе:
  - `Escape` или клавиша панели паузы сбрасывает фокус с поля (`GUI.FocusControl(string.Empty)`).
  - `Return` или `KeypadEnter` вызывает виртуальный метод `OnReturnPressed()` и снимает фокус.
- Абстрактный метод валидации: `protected abstract bool ParseNumericInput(string input)`.

**Что можно читать и менять:**
- Свойства: `TextColor`, `BackgroundColor`, `IsClickable`, `TooltipText`.

**Неочевидные / полезные фичи:**
- Генерация уникального имени контрола через `CreateUniqueControlName` предотвращает баг "залипания" фокуса между разными полями одного меню.

**Рекомендуемые методы:**
- Использовать как базу для специфических числовых парсеров в IMGUI.

**Ограничения:**
- Абстрактный внутренний класс IMGUI.
