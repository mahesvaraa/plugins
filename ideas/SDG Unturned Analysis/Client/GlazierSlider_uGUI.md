### GlazierSlider_uGUI

**Кратко:**  
Основная реализация ползунка-слайдера в Unturned (настройки громкости, поля зрения FOV, чувствительности мыши, крафта предметов) на базе uGUI (`ISleekSlider`).

**Что хранит:**
- Компоненты Unity:
  - `scrollbarComponent: Scrollbar` — стандартный компонент скроллбара Unity.
  - `backgroundImage: Image` — подложка дорожки слайдера.
  - `handleImage: Image` — ручка ползунка.
- Свойства:
  - `Orientation: ESleekOrientation` — вертикальный (`TopToBottom`) или горизонтальный (`LeftToRight`).
  - `Value: float` — нормализованное значение `[0..1]`.
  - `IsInteractable: bool` — доступность для взаимодействия.
- События:
  - `OnValueChanged: Dragged` — вызывается при перетаскивании.

**Основные возможности:**
- Переключение ориентации на лету с перестройкой анкоров дорожки (`UpdateOrientation()`).
- Установка значения без вызова побочных событий: `scrollbarComponent.SetValueWithoutNotify(value)`.
- Поддержка спрайт-свопа тем оформления для состояний ручки: Normal, Highlighted, Selected, Pressed.
- Затемнение прозрачности до 25% при `IsInteractable = false`.

**Что можно читать и менять:**
- Свойства: `Value`, `Orientation`, `IsInteractable`, `BackgroundColor`, `ForegroundColor`.
- Событие: `OnValueChanged`.

**Неочевидные / полезные фичи:**
- В вертикальном режиме Unturned разворачивает слайдер сверху вниз (`Direction.TopToBottom`), чтобы верхнее положение ползунка соответствовало значению 0, а нижнее — 1 (соответствует скроллингу списков).

**Рекомендуемые методы:**
- Использовать во всех ползунках настроек звука, графики и геймплея.

**Ограничения:**
- Внутренний класс uGUI (internal class).
