### GlazierElementBase_uGUI

**Кратко:**  
Ключевой абстрактный базовый класс всех примитивных UI-виджетов Sleek UI в стандартном графическом движке Unturned на базе Unity uGUI.

**Что хранит:**
- Компоненты Unity:
  - `gameObject: GameObject`, `transform: RectTransform`, `AttachmentTransform: RectTransform`.
  - Иерархия: `_parent`, список дочерних элементов `_children`.
  - Ссылка на корневой контроллер: `glazier: Glazier_uGUI`.

**Основные возможности:**
- Полноценная интеграция с системой авто-раскладки Unity:
  - `UseChildAutoLayout` — автоматическое добавление и конфигурирование компонентов `HorizontalLayoutGroup` или `VerticalLayoutGroup`.
  - `ChildPerpendicularAlignment` — выравнивание элементов по перпендикулярной оси (Top, Bottom, MiddleLeft).
  - `IgnoreLayout`, `UseWidthLayoutOverride`, `UseHeightLayoutOverride` — управление компонентом `LayoutElement`.
- Трансформация и анкоры: автоматический расчет `anchorMin`, `anchorMax`, `anchoredPosition` и `sizeDelta` в `UpdateDirtyTransform()`.
- Поддержка быстрого пулинга: `ConstructFromPool()`, `ReleaseIntoPool()`, предотвращающая задержки при частом открытии инвентаря и меню.

**Что можно читать и менять:**
- Свойства лейаута, видимости `IsVisible`, цвета и темы оформления.

**Неочевидные / полезные фичи:**
- Автоматически уничтожает или добавляет компонент `LayoutElement` только при наличии реальной необходимости, минимизируя оверхед опросника макетов Unity.

**Рекомендуемые методы:**
- Использовать как фундамент для изучения компонентов Sleek UI в Unturned.

**Ограничения:**
- Внутренний абстрактный класс uGUI.
