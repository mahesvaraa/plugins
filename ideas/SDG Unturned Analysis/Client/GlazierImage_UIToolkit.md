### GlazierImage_UIToolkit

**Кратко:**  
Внутренняя реализация отображения 2D-изображений в экспериментальном стеке UI Toolkit (`ISleekImage`, `Image`, `VisualElement`).

**Что хранит:**
- Узлы интерфейса:
  - `containerElement: VisualElement` — контейнер узла.
  - `imageElement: Image` — компонент вывода картинки (`scaleMode = ScaleMode.StretchToFill`).
  - `clickable: Clickable` — ленивый манипулятор кликов.
- Свойства: текстура, вращение `_rotationAngle`, цвет `_color`.

**Основные возможности:**
- Синхронизация поворота изображения через кватернион: `imageElement.transform.rotation = Quaternion.AngleAxis(_rotationAngle, Vector3.forward)`.
- Тонирование цвета: `imageElement.tintColor = _color`.
- Ленивое добавление манипулятора кликов ЛКМ и ПКМ (`CreateClickable()`).

**Что можно читать и менять:**
- Свойства: `Texture`, `RotationAngle`, `CanRotate`, `TintColor`, `ShouldDestroyTexture`.
- События: `OnClicked`, `OnRightClicked`.

**Неочевидные / полезные фичи:**
- Узел `imageElement` по умолчанию игнорирует события указателя (`pickingMode = Ignore`), пока не подключены события клика, экономя время на хит-тестах UI Toolkit.

**Рекомендуемые методы:**
- Использовать как пример реализации вывода картинок и иконок в UI Toolkit.

**Ограничения:**
- Внутренний класс UI Toolkit.
