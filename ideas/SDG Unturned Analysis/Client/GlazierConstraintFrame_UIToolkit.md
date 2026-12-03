### GlazierConstraintFrame_UIToolkit

**Кратко:**  
Внутренняя реализация контейнера пропорционального масштабирования в экспериментальном бэкенде UI Toolkit (`ISleekConstraintFrame`).

**Что хранит:**
- Вложенные узлы интерфейса:
  - `containerElement: ConstraintFrameParentElement` — внешний родительский узел с классом `unturned-constraint-frame-container`.
  - `contentElement: ConstraintFrameChildElement` — внутренний целевой узел содержимого с классом `unturned-constraint-frame-content`.
- Свойства: `Constraint`, `AspectRatio`.

**Основные возможности:**
- Динамическая подгонка геометрии через регистрацию коллбэка:
  `containerElement.RegisterCallback<GeometryChangedEvent>(contentElement.OnParentGeometryChanged)`
- Переопределение точки прикрепления дочерних элементов: `_contentContainerOverride = contentElement`.

**Что можно читать и менять:**
- Свойства: `Constraint`, `AspectRatio`.

**Неочевидные / полезные фичи:**
- В отличие от uGUI с готовым `AspectRatioFitter`, в UI Toolkit подгонка соотношения сторон реализована через ручной пересчет размеров дочернего элемента при срабатывании события `GeometryChangedEvent`.

**Рекомендуемые методы:**
- Использовать как пример реализации адаптивных квадратных/широкоформатных рамок в UI Toolkit.

**Ограничения:**
- Внутренний класс UI Toolkit.
