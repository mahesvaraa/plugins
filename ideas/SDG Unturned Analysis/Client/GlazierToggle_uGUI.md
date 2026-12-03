### GlazierToggle_uGUI

**Кратко:**  
Основная реализация интерактивного чекбокса-переключателя в меню Unturned (настройки графики, фильтры серверов, опции сложности) на базе uGUI (`ISleekToggle`).

**Что хранит:**
- Компоненты Unity:
  - `toggleComponent: Toggle` — стандартный контроллер переключателя Unity UI.
  - `backgroundImageComponent: Image` — рамка подложки чекбокса (`BoxSprite`).
  - `foregroundImageComponent: Image` — спрайт галочки/крестика внутри (`ToggleForegroundSprite`).
  - `tooltipComponent: GlazieruGUITooltip` — всплывающая подсказка при наведении мыши.
- Свойства:
  - `Value: bool` — активное состояние.
  - `IsInteractable: bool` — интерактивность.
  - `BackgroundColor: SleekColor`, `ForegroundColor: SleekColor`.
- Событие:
  - `OnValueChanged: Toggled`.

**Основные возможности:**
- Переключение состояния галочки без паразитных вызовов событий: `toggleComponent.SetIsOnWithoutNotify(value)`.
- Спрайт-своп подложки в зависимости от состояний мыши (Normal, Highlighted, Selected, Pressed).
- Поддержка полупрозрачности (25% альфы) при выключении интерактивности `IsInteractable = false`.

**Что можно читать и менять:**
- Свойства: `Value`, `TooltipText`, `IsInteractable`, `BackgroundColor`, `ForegroundColor`.
- Подписка на событие `OnValueChanged`.

**Неочевидные / полезные фичи:**
- Внутренний размер подложки чекбокса составляет 20x20 пикселей внутри 40x40 контейнера, что дает удобную увеличенную зону клика мыши без визуального загромождения интерфейса.

**Рекомендуемые методы:**
- Использовать во всех окнах настроек параметров, где требуются булевы флаги.

**Ограничения:**
- Внутренний класс uGUI (internal class).
