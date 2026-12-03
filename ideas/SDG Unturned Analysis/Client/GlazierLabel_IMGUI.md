### GlazierLabel_IMGUI

**Кратко:**  
Внутренняя реализация статической текстовой надписи в устаревшем графическом интерфейсе IMGUI (`ISleekLabel`).

**Что хранит:**
- Поля:
  - `_text: string`, `_tooltip: string`.
  - `content: GUIContent`, `shadowContent: GUIContent` — контейнеры текста и контурных теней.
  - `fontSizeInt: int`, `fontSizeEnum: ESleekFontSize`.
- Стили оформления:
  - `FontStyle`, `TextAlignment = MiddleCenter`, `TextColor`, `TextContrastContext`, `AllowRichText`.

**Основные возможности:**
- Генерация теней для форматированного текста: `RichTextUtil.makeShadowContent(content)`.
- Отрисовка в цикле IMGUI: `GlazierUtils_IMGUI.drawLabel(...)`.

**Что можно читать и менять:**
- Свойства: `Text`, `TooltipText`, `TextColor`, `FontSize`, `FontStyle`, `TextAlignment`, `AllowRichText`.

**Неочевидные / полезные фичи:**
- В отличие от кнопок, не перехватывает клики мыши, пропуская события дальше по иерархии UI.

**Рекомендуемые методы:**
- Использовать как пример реализации текста с контуром в IMGUI.

**Ограничения:**
- Внутренний класс IMGUI.
