### GlazierConstraintFrame_uGUI

**Кратко:**  
Внутренняя реализация контейнера пропорционального масштабирования в основном движке uGUI (`ISleekConstraintFrame`).

**Что хранит:**
- Компоненты Unity:
  - `contentTransform: RectTransform` — внутренний контейнер содержимого, растянутый на 100% (анкоры 0..1).
  - `aspectRatioFitter: AspectRatioFitter` — стандартный Unity компонент поддержания пропорций.
- Свойства: `_constraint`, `_aspectRatio: float = 1f`.

**Основные возможности:**
- Привязка детей к внутреннему транформу `AttachmentTransform => contentTransform`.
- Автоматическое добавление компонента `AspectRatioFitter`:
  - `aspectMode = AspectRatioFitter.AspectMode.FitInParent`.
  - Динамическое обновление соотношения сторон `aspectRatioFitter.aspectRatio = value`.

**Что можно читать и менять:**
- Свойства: `Constraint`, `AspectRatio`.

**Неочевидные / полезные фичи:**
- Разделение на внешний `transform` и внутренний `contentTransform` предотвращает конфликт анкоров между родительским макетом и компонентом `AspectRatioFitter`.

**Рекомендуемые методы:**
- Использовать для рамок предпросмотра персонажа, иконок экипировки и карт.

**Ограничения:**
- Внутренний класс uGUI (internal class).
