### GlazierButton_uGUI

**Кратко:**  
Основная реализация интерактивной кнопки во всем современном интерфейсе Unturned (`ISleekButton`, `ISleekLabel`, `ISleekWithTooltip`).

**Что хранит:**
- Компоненты Unity:
  - `buttonComponent: ButtonEx` — кастомный компонент кнопки с поддержкой ПКМ.
  - `imageComponent: Image` — девятисегментная подложка фона кнопки (`Sliced Image`).
  - `textComponent: TextMeshProUGUI` — текстовая надпись на кнопке.
  - `tooltipComponent: GlazieruGUITooltip` — всплывающая подсказка.
- События:
  - `OnClicked: ClickedButton` — клик ЛКМ.
  - `OnRightClicked: ClickedButton` — клик ПКМ.

**Основные возможности:**
- Интерактивные состояния кнопки:
  - Плавная смена спрайтов (`Selectable.Transition.SpriteSwap`): нормальный (`BoxSprite`), наведение (`BoxHighlightedSprite`), фокус (`BoxSelectedSprite`), нажатие (`BoxPressedSprite`).
  - Затемнение прозрачности (`color.a *= 0.25f`), если `IsClickable == false`.
- Полноценная поддержка пулинга: `ReleaseIntoPool()` и `ConstructFromButtonPool(ButtonPoolData)`.

**Что можно читать и менять:**
- Свойства: `Text`, `TooltipText`, `IsClickable`, `BackgroundColor`, `TextColor`, `FontSize`, `FontStyle`.
- Подписка на события: `button.OnClicked += handler`, `button.OnRightClicked += handler`.

**Неочевидные / полезные фичи:**
- В отличие от стандартного `UnityEngine.UI.Button`, компонент `ButtonEx` позволяет отлавливать клик правой кнопкой мыши (ПКМ), что используется для быстрых действий в инвентаре (разрядить оружие, экипировать, выбросить).

**Рекомендуемые методы:**
- Использовать как ключевой интерактивный элемент при разработке Sleek UI окон.

**Ограничения:**
- Внутренний класс uGUI (internal class).
