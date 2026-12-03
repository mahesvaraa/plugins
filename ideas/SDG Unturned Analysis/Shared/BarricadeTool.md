### BarricadeTool

**Кратко:**  
Вспомогательный статический инструмент создания и инициализации игровых объектов баррикад в Unity сцене. Инстанциирует префабы, настраивает физические слои и автоматически навешивает соответствующие интерактивные компоненты в зависимости от типа постройки (`EBuild`).

**Что хранит:**
- Статические методы генерации объектов без внутреннего состояния.

**Основные возможности:**
- Инстанциирование префаба баррикады и прикрепление к родителю: метод `getBarricade(...)`.
- Автоматическое добавление функциональных компонентов на основе `asset.build`:
  - Двери, люки, ворота: `InteractableDoor`
  - Кровати: `InteractableBed`
  - Хранилища и ящики: `InteractableStorage`
  - Растения/грядки: `InteractableFarm`
  - Огонь, костры, печи: `InteractableFire`, `InteractableOven`, `TemperatureTrigger`
  - Ловушки, растяжки: `InteractableTrap`, `InteractableTrapTrigger`
  - Взрывчатка: `InteractableCharge`
  - Генераторы и прожекторы: `InteractableGenerator`, `InteractableSpot`
  - Защитные поля, кислородные станции: `InteractableSafezone`, `InteractableOxygenator`
  - Таблички и записки: `InteractableSign`
  - Клейм-флаги (приватные зоны): `InteractableClaim`
  - Ордынские маяки: `InteractableBeacon`
  - Добыча ресурсов: `InteractableOil`, `InteractableRainBarrel`, `InteractableTank`
  - Турели: `InteractableSentry`, `InteractablePower`
  - Библиотеки, манекены, стереосистемы: `InteractableLibrary`, `InteractableMannequin`, `InteractableStereo`
- Добавление компонентов здоровья и разборки (`Interactable2HP`, `Interactable2SalvageBarricade`).
- Спавн навмеш-преград для зомби на сервере (`Nav`).

**Что можно читать и менять:**
- Основной метод: `BarricadeTool.getBarricade(parent, hp, owner, group, pos, rot, id, state, asset)` — возвращает созданный `Transform`.

**Неочевидные / полезные фичи:**
- На сервере автоматически инстанциирует `Nav` коллайдеры для дверей и ворот и крепит их к петлям (`Hinge`), чтобы зомби не могли проходить сквозь закрытые двери.
- Автоматически создает триггеры тепла/горения (`TemperatureTrigger`) для костров.
- Управляет прозрачностью под водой на клиенте через `WaterHeightTransparentSort`.

**Рекомендуемые методы:**
- Использовать `BarricadeTool.getBarricade(...)` при создании постройки из кода.

**Ограничения:**
- Чисто фабричный метод инстанциирования и сборки компонентов Unity.

---
