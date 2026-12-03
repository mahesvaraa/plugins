### GlazierScrollView_uGUI

**Кратко:**  
Основная реализация списков и окон с прокруткой в Unturned (список серверов, крафт, лобби мастерской, окно чата) на базе uGUI (`ISleekScrollView`).

**Что хранит:**
- Компоненты Unity:
  - `scrollRectComponent: ScrollRectEx` — кастомный компонент скролла без инерции (`Clamped`).
  - `RectMask2D` — отсечение элементов за пределами вьюпорта без траты Draw Calls на трафарет.
  - `contentTransform: RectTransform` — виртуальный контейнер элементов.
  - Полосы прокрутки: `horizontalScrollbarComponent`, `verticalScrollbarComponent`.
- Свойства:
  - `ScaleContentToWidth`, `ScaleContentToHeight`, `ContentScaleFactor`.
  - `ContentSizeOffset`, `AlignContentToBottom`, `ContentUseManualLayout`.
- События:
  - `OnNormalizedValueChanged: Action<Vector2>`.

**Основные возможности:**
- Масштабирование контента и динамическое управление полосами прокрутки (`AutoHideAndExpandViewport`).
- Автовыравнивание содержимого снизу (`AlignContentToBottom`): критично для окон чата и логов.
- Поддержка вертикальных автолейаутов: при `ContentUseManualLayout = false` автоматически монтирует `VerticalLayoutGroup` и `ContentSizeFitter`.
- Прокрутка программно: `ScrollToTop()` (позиция 1.0) и `ScrollToBottom()` (позиция 0.0).

**Что можно читать и менять:**
- Свойства: `NormalizedVerticalPosition`, `ContentSizeOffset`, `VerticalScrollbarVisibility`, `HandleScrollWheel`.
- Подписка на событие `OnNormalizedValueChanged`.

**Неочевидные / полезные фичи:**
- Чувствительность колеса мыши динамически масштабируется через глобальный множитель настроек `GlazierBase.ScrollViewSensitivityMultiplier * 40f`, обеспечивая одинаковый комфорт прокрутки на любых мышках и тачпадах.

**Рекомендуемые методы:**
- Использовать как базовый контейнер для любых динамических списков элементов (списки серверов, игроков, предметов).

**Ограничения:**
- Внутренний класс uGUI (internal class).
