### GlazierUtils_UIToolkit

**Кратко:**  
Внутренний статический класс утилит конфигурации манипуляторов ввода, теней текста и стилей Flexbox в подсистеме UI Toolkit.

**Что хранит:**
- Вспомогательные методы настройки манипуляторов и CSS/USS-стилей.

**Основные возможности:**
- Расширение манипуляторов клика мыши:
  `AddClickableActivators(Clickable clickable)`
  - Добавляет фильтры активации для правой кнопки мыши (ПКМ) и сочетаний с зажатой клавишей `Control` (Ctrl+ЛКМ, Ctrl+ПКМ).
- Наложение теней и контуров текста через свойства стилей UI Toolkit:
  `ApplyTextContrast(IStyle style, ETextContrastContext contrastContext, float alpha)`
  - Конфигурирует структуру `TextShadow` (смещение, радиус размытия `blurRadius`) и `unityTextOutlineWidth`.
- Оптимизация памяти стилей USS: методы `GetFontStyle` и `GetTextAlignment` возвращают `StyleKeyword.Null`, если значение совпадает со стилями по умолчанию (`:root`), избегая дублирования инлайн-стилей.

**Что можно читать и менять:**
- Статические методы: `AddClickableActivators`, `ApplyTextContrast`, `GetFontSize`, `GetFontStyle`, `GetTextAlignment`.

**Неочевидные / полезные фичи:**
- Стандартный `Clickable` в UI Toolkit реагирует только на ЛКМ без модификаторов. Метод `AddClickableActivators` устраняет это ограничение движка, позволяя Unturned обрабатывать контекстные действия инвентаря на ПКМ.

**Рекомендуемые методы:**
- Использовать как эталон настройки ввода и текстовых теней в UI Toolkit.

**Ограничения:**
- Внутренний статический класс UI Toolkit.
