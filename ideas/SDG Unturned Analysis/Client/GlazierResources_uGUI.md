### GlazierResources_uGUI

**Кратко:**  
Ключевой внутренний статический класс графических ресурсов, материалов шрифтов и тем современного интерфейса Unturned на базе uGUI.

**Что хранит:**
- Темы оформления:
  - `lightTheme: GlazierTheme_uGUI` (`"UI/Glazier_uGUI/LightTheme"`).
  - `darkTheme: GlazierTheme_uGUI` (`"UI/Glazier_uGUI/DarkTheme"`).
  - `Theme: GlazierTheme_uGUI` — активная тема (переключается флагом `OptionsSettings.proUI`).
- Шейдерные материалы TextMeshPro:
  - `FontMaterial_Default: StaticResourceRef<Material>` — стандартный материал текста.
  - `FontMaterial_Outline: StaticResourceRef<Material>` — материал с контурной обводкой.
  - `FontMaterial_Shadow: StaticResourceRef<Material>` — материал с тенью текста.
  - `FontMaterial_Tooltip: StaticResourceRef<Material>` — материал текста подсказок.
- Графика:
  - `Font: StaticResourceRef<TMP_FontAsset>` — базовый шрифт игры Liberation Sans (`"UI/Glazier_uGUI/LiberationSans"`).
  - `TooltipShadowSprite: StaticResourceRef<Sprite>` — спрайт тени всплывающих подсказок.

**Основные возможности:**
- Централизованное управление визуальным стилем всего интерфейса Unturned.
- Поддержка темного интерфейса Gold Upgrade (`proUI`).
- Предоставление готовых материалов для оптимизированного рендеринга текста через батчинг Unity.

**Что можно читать и менять:**
- Свойства: `Theme`, `Font`, `TooltipShadowSprite`, ссылки на материалы шрифта.

**Неочевидные / полезные фичи:**
- Использование единого базового ассета шрифта `LiberationSans` и четырех предсозданных материалов позволяет игре рендерить весь текст на экране с минимальным числом переключений шейдерных состояний GPU.

**Рекомендуемые методы:**
- Использовать при необходимости кастомной стилизации окон модов под нативный стиль Unturned.

**Ограничения:**
- Внутренний статический класс uGUI.
