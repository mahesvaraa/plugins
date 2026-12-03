### GlazierFloat64Field_uGUI

**Кратко:**  
Основная реализация поля ввода чисел двойной точности (`double`) в графическом движке uGUI (`ISleekFloat64Field`).

**Что хранит:**
- Компоненты:
  - Наследует `GlazierNumericField_uGUI` с `TMP_InputField`.
  - `_state: double` — 64-битное число повышенной точности.
- События:
  - `OnValueChanged: TypedDouble` — изменение числа в реальном времени.

**Основные возможности:**
- Настройка `fieldComponent.contentType = TMP_InputField.ContentType.DecimalNumber`.
- Парсинг 64-битных чисел `double.TryParse(input, out _state)`.
- Синхронизация текста `NumberToString() => Value.ToString("F3")`.

**Что можно читать и менять:**
- Свойство `Value`.
- Подписка на событие `OnValueChanged`.

**Неочевидные / полезные фичи:**
- Обеспечивает отображение тонких настроек физики и таймингов без потери младших разрядов точности.

**Рекомендуемые методы:**
- Использовать для ввода точных физических параметров и времени.

**Ограничения:**
- Внутренний класс uGUI (internal class).
