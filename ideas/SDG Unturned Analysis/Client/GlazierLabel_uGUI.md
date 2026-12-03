### GlazierLabel_uGUI

**Кратко:**  
Основная реализация текстовых меток и надписей в графическом интерфейсе Unturned (`ISleekLabel`, `TextMeshProUGUI`).

**Что хранит:**
- Компоненты Unity:
  - `textComponent: TextMeshProUGUI` — векторный компонент рендеринга шрифтов Signed Distance Field (SDF).
- Стили оформления:
  - `_textColor: SleekColor`, `_fontSize: ESleekFontSize`, `_fontStyle: FontStyle`, `_fontAlignment: TextAnchor`.
  - `_contrastContext: ETextContrastContext` — шейдерные материалы контурных теней.

**Основные возможности:**
- Векторный рендеринг шрифтов без пикселизации при любом разрешении экрана (от 720p до 4K).
- Поддержка разметки Rich Text (HTML-теги цветов, жирности, ссылок).
- Пулинг текстовых компонентов: `ReleaseIntoPool()` и `ConstructFromLabelPool(LabelPoolData)`.
- Синхронизация палитры и материалов теней: `SynchronizeColors()`.

**Что можно читать и менять:**
- Свойства: `Text`, `TextColor`, `FontSize`, `FontStyle`, `TextAlignment`, `AllowRichText`, `TextContrastContext`.

**Неочевидные / полезные фичи:**
- Автоматически отключает `raycastTarget = false`, гарантируя, что длинные текстовые надписи не будут случайно блокировать клики по кнопкам за ними.

**Рекомендуемые методы:**
- Использовать как основной инструмент вывода текста во всех окнах Sleek UI.

**Ограничения:**
- Внутренний класс uGUI (internal class).
