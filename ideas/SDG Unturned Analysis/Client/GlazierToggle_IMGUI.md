### GlazierToggle_IMGUI

**Кратко:**  
Внутренняя реализация чекбокса-переключателя (Toggle) в устаревшем графическом интерфейсе IMGUI (`ISleekToggle`).

**Что хранит:**
- Поля:
  - `Value: bool` — состояние включен/выключен.
  - `TooltipText: string` — текст подсказки (хранится внутри `GUIContent content`).
  - `IsInteractable: bool = true` — доступность для клика.
  - `BackgroundColor: SleekColor`, `ForegroundColor: SleekColor`.
- Событие:
  - `OnValueChanged: Toggled` — вызывается при клике со сменной состояния.

**Основные возможности:**
- Отрисовка поля чекбокса:
  `GlazierUtils_IMGUI.drawToggle(drawRect, BackgroundColor, Value, content)`
- Дефолтный квадратный размер: 40x40 пикселей (`SizeOffset_X = 40f`, `SizeOffset_Y = 40f`).

**Что можно читать и менять:**
- Свойства: `Value`, `TooltipText`, `IsInteractable`, цвета.
- Подписка на событие `OnValueChanged`.

**Неочевидные / полезные фичи:**
- Автоматически синхронизирует всплывающую подсказку тултипа при ее назначении через создание нового `GUIContent`.

**Рекомендуемые методы:**
- Использовать как пример чекбокса в IMGUI.

**Ограничения:**
- Внутренний класс IMGUI.
