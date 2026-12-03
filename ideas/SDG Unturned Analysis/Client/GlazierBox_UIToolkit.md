### GlazierBox_UIToolkit

**Кратко:**  
Внутренняя реализация прямоугольной панели Box в экспериментальном движке UI Toolkit (`ISleekBox`, `ISleekLabel`, `ISleekWithTooltip`).

**Что хранит:**
- Узлы интерфейса:
  - `boxElement: VisualElement` — узел контейнера с CSS-классом `unturned-box`.
  - `labelElement: Label` — узел текста с CSS-классом `unturned-box-label`.
- Свойства стиля: цвета `_textColor`, `_backgroundColor`, шрифты `_fontStyle`, выравнивание `_fontAlignment`.

**Основные возможности:**
- Отрисовка фоновой плашки и центрированного текста в модели верстки UI Toolkit.
- Автоматическое скрытие узла текста (`display: None`, `visibility: Hidden`), если строка `Text` пуста, для оптимизации рендеринга.
- Применение теней контраста: `SynchronizeTextContrast()`.

**Что можно читать и менять:**
- Свойства `Text`, `TooltipText`, `BackgroundColor`, `TextColor`, `FontSize`, `FontStyle`, `TextAlignment`.

**Неочевидные / полезные фичи:**
- Цвет фона управляется через стиль `unityBackgroundImageTintColor`, сохраняя текстурные паттерны рамки.

**Рекомендуемые методы:**
- Использовать как эталон реализации панелей в UI Toolkit.

**Ограничения:**
- Внутренний класс UI Toolkit.
