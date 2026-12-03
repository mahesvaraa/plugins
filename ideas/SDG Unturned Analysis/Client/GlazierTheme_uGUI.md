### GlazierTheme_uGUI

**Кратко:**  
Внутренний класс загрузки и хранения графических ассетов темы интерфейса uGUI (спрайты рамок, кнопок, чекбоксов и слайдеров).

**Что хранит:**
- Статические ссылки на спрайты:
  - `BoxSprite: StaticResourceRef<Sprite>` — обычный спрайт рамки/кнопки (`prefix + "/Box"`).
  - `BoxHighlightedSprite: StaticResourceRef<Sprite>` — спрайт наведения курсора (`prefix + "/Box_Highlighted"`).
  - `BoxSelectedSprite: Sprite` — спрайт выбранного элемента (указывает на `BoxHighlightedSprite`).
  - `BoxPressedSprite: StaticResourceRef<Sprite>` — спрайт нажатия (`prefix + "/Box_Pressed"`).
  - `SliderBackgroundSprite: StaticResourceRef<Sprite>` — дорожка слайдера (`prefix + "/Slider_Background"`).
  - `ToggleForegroundSprite: StaticResourceRef<Sprite>` — галочка переключателя (`prefix + "/Toggle_Foreground"`).

**Основные возможности:**
- Централизованная ленивая загрузка ресурсов темы из папок ресурсов Unity (`UI/Glazier_uGUI/LightTheme` или `UI/Glazier_uGUI/DarkTheme`).
- Поддержка быстрого доступа к спрайтам для состояний `SpriteState` кнопок и скроллбаров.

**Что можно читать и менять:**
- Свойства спрайтов темы интерфейса.

**Неочевидные / полезные фичи:**
- Использование `StaticResourceRef<Sprite>` откладывает реальную загрузку текстуры в память до момента первого обращения к ней в коде.

**Рекомендуемые методы:**
- Использовать как пример структурирования наборов спрайтов UI.

**Ограничения:**
- Внутренний класс темы uGUI.
