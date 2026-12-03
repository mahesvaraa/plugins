### ConvenientSavedataImplementation

**Кратко:**  
Внутренняя реализация интерфейса `IConvenientSavedata`, хранящая типизированные словари для сохранения в JSON.

**Что хранит:**
- Словари по типам:
  - `Strings: Dictionary<string, string>`
  - `DateTimes: Dictionary<string, DateTime>`
  - `Booleans: Dictionary<string, bool>`
  - `Integers: Dictionary<string, long>`
  - `Flags: HashSet<string>`
- Флаг наличия несохраненных изменений: `isDirty: bool` (помечен `[JsonIgnore]`).

**Основные возможности:**
- Методы чтения и записи:
  - `read(string key, out string value)` / `write(string key, string value)`
  - `read(string key, out DateTime value)` / `write(string key, DateTime value)`
  - `read(string key, out bool value)` / `write(string key, bool value)`
  - `read(string key, out long value)` / `write(string key, long value)`
- Проверка и установка булевых флагов: `hasFlag(string flag)`, `setFlag(string flag)`.
- Удаление ключей: `DeleteBool(key)`, `DeleteInteger(key)`.

**Что можно читать и менять:**
- Поля словарей, флаг `isDirty`.
- Методы `read`, `write`, `hasFlag`, `setFlag`, `Delete*`.

**Неочевидные / полезные фичи:**
- Автоматически выставляет `isDirty = true` при любом вызове записи или добавлении флага, информируя систему о необходимости сброса на диск.

**Рекомендуемые методы:**
- Использовать через интерфейс `ConvenientSavedata.get()`.

**Ограничения:**
- Внутренний служебный класс.
