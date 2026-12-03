### GlazierNumericField_UIToolkit

**Кратко:**  
Абстрактный базовый класс числовых полей ввода в экспериментальном интерфейсе UI Toolkit (`ISleekNumericField`, `ISleekWithTooltip`).

**Что хранит:**
- Наследует `GlazierStringField_UIToolkit` со стандартным полем `TextField`.

**Основные возможности:**
- Валидация изменений через событие UI Toolkit `ChangeEvent<string>`:
  `protected override void OnControlValueChanged(ChangeEvent<string> changeEvent)`
  - При неудачном парсинге `ParseNumericInput` автоматически восстанавливает валидный текст через `SynchronizeText()`.
- Абстрактные методы перевода и парсинга: `ParseNumericInput` и `NumberToString`.

**Что можно читать и менять:**
- Поля и свойства базового строкового поля UI Toolkit.

**Неочевидные / полезные фичи:**
- Защищает верстку и данные от некорректного ручного ввода пользователя при наборе с клавиатуры.

**Рекомендуемые методы:**
- Использовать как базу для числовых полей в UI Toolkit.

**Ограничения:**
- Абстрактный внутренний класс UI Toolkit.
