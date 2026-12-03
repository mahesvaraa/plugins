### GlazierImage_uGUI

**Кратко:**  
Основная реализация отображения 2D-текстур, иконок предметов и аватаров в интерфейсе Unturned (`ISleekImage`, `RawImage`).

**Что хранит:**
- Компоненты Unity:
  - `rawImageComponent: RawImage` — компонент вывода текстуры.
  - `pivotTransform: RectTransform` — промежуточный центрированный пивот для вращения картинки.
  - `buttonComponent: ButtonEx` — лениво добавляемый компонент кликабельности (ЛКМ/ПКМ).
- Свойства:
  - `Texture: Texture`, `RotationAngle: float`, `CanRotate: bool`.
  - `TintColor: SleekColor`, `ShouldDestroyTexture: bool`.
- События:
  - `OnClicked: Action`, `OnRightClicked: Action`.

**Основные возможности:**
- Вращение иконки относительно центра: `pivotTransform.localRotation = Quaternion.Euler(0f, 0f, -_angle)`.
- Ленивое превращение в кнопку: компонент `ButtonEx` инстанцируется только тогда, когда сторонний код подписался на `OnClicked` или `OnRightClicked`.
- Утилизация текстуры в видеопамяти при вызове `InternalDestroy()`.
- Поддержка пулинга: `ReleaseIntoPool()` и `ConstructFromImagePool(ImagePoolData)`.

**Что можно читать и менять:**
- Свойства: `Texture`, `RotationAngle`, `CanRotate`, `TintColor`, `ShouldDestroyTexture`.
- Методы: `UpdateTexture()`, `SetTextureAndShouldDestroy()`.
- События: `OnClicked`, `OnRightClicked`.

**Неочевидные / полезные фичи:**
- Для обхода бага движка Unity uGUI, если текстура равна `null`, виджет всегда назначает дефолтный белый пиксель `GlazierResources.PixelTexture`, но выставляет прозрачность в ноль, предотвращая лишние рендер-вызовы.

**Рекомендуемые методы:**
- Использовать как ключевой элемент отображения спрайтов, карт и иконок предметов в модах.

**Ограничения:**
- Внутренний класс uGUI (internal class).
