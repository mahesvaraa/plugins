### GlazierImage_IMGUI

**Кратко:**  
Внутренний компонент отображения текстур и 2D-картинок в легаси-интерфейсе IMGUI (`ISleekImage`, `ISleekElement`).

**Что хранит:**
- Параметры текстуры:
  - `Texture: Texture` — исходная текстура или спрайт.
  - `RotationAngle: float`, `CanRotate: bool` — угол поворота в градусах.
  - `TintColor: SleekColor` — цвет тонирования (тинт).
  - `ShouldDestroyTexture: bool` — флаг очистки текстуры из видеопамяти при удалении виджета.
- События:
  - `OnClicked: System.Action`, `OnRightClicked: System.Action`.

**Основные возможности:**
- Отрисовка текстуры под прямым или произвольным углом:
  - `GlazierUtils_IMGUI.drawImageTexture`
  - `GlazierUtils_IMGUI.drawAngledImageTexture`
- Превращение картинки в кликабельную иконку: создает невидимую кнопку поверх изображения при наличии подписчиков на события клика.
- Корректная утилизация текстур в `InternalDestroy()`.

**Что можно читать и менять:**
- Свойства: `Texture`, `RotationAngle`, `CanRotate`, `TintColor`, `ShouldDestroyTexture`.
- Методы: `UpdateTexture()`, `SetTextureAndShouldDestroy()`.

**Неочевидные / полезные фичи:**
- Флаг `ShouldDestroyTexture` критически важен для динамически сгенерированных текстур иконок (например, превью скинов в памяти), предотвращая утечки VRAM при закрытии инвентаря.

**Рекомендуемые методы:**
- Использовать как пример реализации поворота и кликов картинок в IMGUI.

**Ограничения:**
- Внутренний класс IMGUI.
