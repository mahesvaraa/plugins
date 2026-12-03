### Data

**Кратко:**  
Центральный универсальный класс Unturned для парсинга, чтения, записи и валидации текстовых файлов конфигураций, ассетов и сохранений в формате ключ-значение (`.dat`) и таблиц (`.csv`).

**Что хранит:**
- Словарь распарсенных пар ключ-значение: `data: Dictionary<string, string>`.
- Контрольный SHA1-хэш исходного контента: `_hash: byte[]`.
- Список обнаруженных синтаксических ошибок и дубликатов: `errors: List<string>`.
- Флаг разделителя CSV: `isCSV: bool` (запятая вместо пробела).
- Флаг пустого файла: `isEmpty: bool`.

**Основные возможности:**
- **Чтение типизированных значений:**
  - Строки и перечисления: `readString`, `TryReadString`, `readEnum<T>`.
  - Булевы флаги: `readBoolean` (распознает `"y"`, `"1"`, `"true"`).
  - Числа всех разрядностей: `readByte`, `readSByte`, `readInt16`, `readUInt16`, `readInt32`, `readUInt32`, `readInt64`, `readUInt64`, `readSingle`.
  - Геометрия и цвет: `readVector3`, `readQuaternion`, `readColor`, `ReadColor32RGB`.
  - Идентификаторы: `readSteamID`, `readGUID`, `ReadGuidOrLegacyId`.
  - Ссылки на ассеты: `readAssetReference<T>`, `readMasterBundleReference<T>`, `ReadAudioReference`.
- **Запись значений:**
  - Методы `writeString`, `writeBoolean`, `writeByte`, `writeInt32`, `writeSingle`, `writeVector3`, `writeColor`, `writeGUID` и др.
- **Экспорт контента:**
  - Генерация полного текста: `getFile(): string`.
  - Экспорт в массив строк: `getLines(): string[]`.
  - Фильтрация пар: `getValuesWithKey`, `getKeysWithValue`.

**Что можно читать и менять:**
- Свойства: `hash`, `isEmpty`, `errors`, `isCSV`.
- Методы: вся группа `read*`, `write*`, `getFile`, `getLines`, `reset`, `log`.

**Неочевидные / полезные фичи:**
- Автоматически отслеживает дублирующиеся ключи в файле через `AddError`, помогая отлаживать опечатки в `.dat` файлах модов.
- Корректно игнорирует однострочные комментарии, начинающиеся с `//`.
- Метод `ReadGuidOrLegacyId` поддерживает бесшовный переход от старых 16-битных ID предметов к новым 128-битным GUID.

**Рекомендуемые методы:**
- Использовать как основной инструмент для чтения и записи файлов конфигураций и ассетов.

**Ограничения:**
- Не поддерживает вложенные структуры (для них используется `IDatNode` / `DatDictionary`).
