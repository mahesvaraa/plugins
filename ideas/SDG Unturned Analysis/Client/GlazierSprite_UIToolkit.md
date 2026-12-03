### GlazierSprite_UIToolkit

**Кратко:**  
Внутренняя реализация отображения 2D-спрайтов в экспериментальном стеке UI Toolkit (`ISleekSprite`, `Image`).

**Что хранит:**
- Компоненты:
  - `control: Image` — целевой компонент картинки.
  - `tiledImagesContainer: VisualElement` — специальный контейнер для эмуляции мозаики.
  - `hackTiledImages: List<Image>` — пул динамических картинок для тайлинга.
- Свойства: `Sprite`, `TintColor`, `DrawMethod`, `TileRepeatHintForUITK`.

**Основные возможности:**
- Поддержка Regular, Sliced (через `control.style.backgroundImage`) и Tiled режимов.
- Эмуляция тайлинга: поскольку в ранних версиях UI Toolkit отсутствует встроенный режим мозаики спрайтов, класс создает процедурную сетку вложенных элементов `Image` с процентным позиционированием (`UpdateTiledImages()`).

**Что можно читать и менять:**
- Свойства: `Sprite`, `TintColor`, `DrawMethod`, `TileRepeatHintForUITK`.
- Событие: `OnClicked`.

**Неочевидные / полезные фичи:**
- Хранит подсказку количества повторов тайлов `TileRepeatHintForUITK: Vector2Int` специально для адаптации под движок UI Toolkit.

**Рекомендуемые методы:**
- Использовать как пример реализации сложного тайлинга спрайтов в UI Toolkit.

**Ограничения:**
- Внутренний класс UI Toolkit.
