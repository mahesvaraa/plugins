### GlazierUInt16Field_uGUI

**Кратко:**  
Основная реализация поля ввода 16-битных целых чисел без знака (`ushort`) в интерфейсе uGUI (`ISleekUInt16Field`).

**Что хранит:**
- Компоненты:
  - Наследует `GlazierNumericField_uGUI` с полем ввода `TMP_InputField`.
  - `_state: ushort` — текущее значение.
  - `MinValue: ushort`, `MaxValue: ushort = 65535`.
- Событие:
  - `OnValueChanged: TypedUInt16`.

**Основные возможности:**
- Ограничение ввода целыми числами: `TMP_InputField.ContentType.IntegerNumber`.
- Автоматический клампинг значения к диапазону `[MinValue..MaxValue]`.
- Парсинг `ushort.TryParse`.

**Что можно читать и менять:**
- Свойства: `Value`, `MinValue`, `MaxValue`.
- Событие: `OnValueChanged`.

**Неочевидные / полезные фичи:**
- Стандартное поле для ввода сетевого порта сервера в меню "Connect" и ID предметов в редакторе уровней.

**Рекомендуемые методы:**
- Использовать для ввода портов и ID предметов в Unturned.

**Ограничения:**
- Внутренний класс uGUI (internal class).
