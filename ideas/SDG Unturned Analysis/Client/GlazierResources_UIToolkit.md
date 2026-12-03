### GlazierResources_UIToolkit

**Кратко:**  
Внутренний статический класс ресурсов стилей и тем для бэкенда UI Toolkit.

**Что хранит:**
- Таблицы стилей:
  - `LightTheme: StaticResourceRef<ThemeStyleSheet>` (`"UI/Glazier_UIToolkit/UnturnedLightTheme"`).
  - `DarkTheme: StaticResourceRef<ThemeStyleSheet>` (`"UI/Glazier_UIToolkit/UnturnedDarkTheme"`).
  - `Theme: ThemeStyleSheet` — свойство активной темы с учетом `OptionsSettings.proUI`.

**Основные возможности:**
- Переключение активного визуального стиля через таблицы стилей UI Toolkit `ThemeStyleSheet`.

**Что можно читать и менять:**
- Свойства чтения: `Theme`, `LightTheme`, `DarkTheme`.

**Неочевидные / полезные фичи:**
- Поддерживает переключение на темную тему Gold Upgrade.

**Рекомендуемые методы:**
- Использовать для получения активных стилей UI Toolkit.

**Ограничения:**
- Внутренний статический класс.
