### GlazierBox_uGUI

**Кратко:**  
Внутренняя реализация панели с рамкой, фоном и текстом в основном графическом движке uGUI (`ISleekBox`, `ISleekLabel`, `ISleekWithTooltip`).

**Что хранит:**
- Компоненты Unity:
  - `imageComponent: Image` — девятисегментный спрайт фона (`Image.Type.Sliced`).
  - `textComponent: TextMeshProUGUI` — текстовый компонент заголовка/содержимого.
  - `tooltipComponent: GlazieruGUITooltip` — всплывающая подсказка при наведении.
- Параметры оформления:
  - `_backgroundColor: SleekColor`, `_textColor: SleekColor`.
  - `_fontSize: ESleekFontSize`, `_fontStyle: FontStyle`, `_fontAlignment: TextAnchor`.
  - `_contrastContext: ETextContrastContext` — стиль контурных теней текста.

**Основные возможности:**
- Отображение фоновой рамки окна инвентаря, карточки предмета или диалогового окна.
- Поддержка всплывающего тултипа: свойство `TooltipText`.
- Интеграция с пулингом: `ReleaseIntoPool()` и `ConstructFromBoxPool(BoxPoolData)`.
- Синхронизация палитры и тем оформления: `SynchronizeColors()` и `SynchronizeTheme()`.

**Что можно читать и менять:**
- Свойства: `Text`, `TooltipText`, `TextColor`, `BackgroundColor`, `FontSize`, `FontStyle`, `TextAlignment`, `AllowRichText`.

**Неочевидные / полезные фичи:**
- В отличие от кнопки, для текста `textComponent.raycastTarget = false`, а для фона `imageComponent.raycastTarget = true`, что обеспечивает корректное срабатывание событий наведения мыши для показа тултипа по всей площади рамки.

**Рекомендуемые методы:**
- Использовать для создания стилизованных плашечных панелей в Sleek UI.

**Ограничения:**
- Внутренний класс uGUI (internal class).
