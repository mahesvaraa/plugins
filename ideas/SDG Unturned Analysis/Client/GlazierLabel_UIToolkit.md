### GlazierLabel_UIToolkit

**Кратко:**  
Внутренняя реализация текстовой метки в экспериментальном стеке UI Toolkit (`ISleekLabel`, `Label`).

**Что хранит:**
- Узлы интерфейса:
  - `containerElement: VisualElement` — узел контейнера `unturned-label`.
  - `labelElement: Label` — узел текста `unturned-box-label`.
- Свойства: `_text`, `_tooltip`, `_textColor`, `_fontStyle`, `_fontAlignment`.

**Основные возможности:**
- Вывод текста с поддержкой Flexbox макета.
- Регулировка стилей шрифта, жирности и выравнивания `unityTextAlign`.
- Применение теней контраста: `SynchronizeTextContrast()`.

**Что можно читать и менять:**
- Свойства: `Text`, `tooltipText`, `TextColor`, `FontSize`, `FontStyle`, `TextAlignment`, `AllowRichText`.

**Неочевидные / полезные фичи:**
- Оба узла имеют `pickingMode = PickingMode.Ignore`, исключая блокировку событий курсора.

**Рекомендуемые методы:**
- Использовать как пример текстового виджета в UI Toolkit.

**Ограничения:**
- Внутренний класс UI Toolkit.
