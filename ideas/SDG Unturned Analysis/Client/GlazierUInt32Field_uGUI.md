### GlazierUInt32Field_uGUI

**Кратко:**  
Основная реализация поля ввода 32-битных беззнаковых чисел (`uint`) в интерфейсе uGUI (`ISleekUInt32Field`).

**Что хранит:**
- Компоненты:
  - Наследует `GlazierNumericField_uGUI` с полем ввода `TMP_InputField`.
  - `_state: uint` — 32-битное беззнаковое состояние.
- Событие:
  - `OnValueChanged: TypedUInt32`.

**Основные возможности:**
- Настройка `fieldComponent.contentType = TMP_InputField.ContentType.IntegerNumber`.
- Парсинг беззнаковых целых чисел `uint.TryParse(input, out _state)`.

**Что можно читать и менять:**
- Свойство `Value`.
- Событие `OnValueChanged`.

**Неочевидные / полезные фичи:**
- Предотвращает ввод отрицательных чисел благодаря валидатору `uint.TryParse`.

**Рекомендуемые методы:**
- Использовать для ввода 32-битных идентификаторов и счетчиков опыта/валюты.

**Ограничения:**
- Внутренний класс uGUI (internal class).
