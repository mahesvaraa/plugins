### EItemType

**Кратко:**  
Фундаментальное перечисление типов предметов инвентаря в Unturned (`ItemAsset.type`). Определяет механику использования, поведение при экипировке и слот размещения.

**Что хранит:**
- Полный перечень категорий предметов:
  - Одежда и броня: `HAT`, `PANTS`, `SHIRT`, `MASK`, `BACKPACK`, `VEST`, `GLASSES`.
  - Оружие и модули: `GUN`, `MELEE`, `THROWABLE`, `SIGHT`, `TACTICAL`, `GRIP`, `BARREL`, `MAGAZINE`.
  - Выживание и медицина: `FOOD`, `WATER`, `MEDICAL`, `FILTER`.
  - Строительство и оборона: `BARRICADE`, `STRUCTURE`, `STORAGE`, `BEACON`, `FARM`, `TRAP`, `SENTRY`, `TANK`, `GENERATOR`, `LIBRARY`.
  - Инструменты и взрывчатка: `TOOL`, `FUEL`, `REFILL`, `GROWER`, `OPTIC`, `FISHER`, `DETONATOR`, `CHARGE`, `COMPASS`, `MAP`, `KEY`, `BOX`.
  - Обслуживание техники: `VEHICLE_REPAIR_TOOL`, `TIRE`, `OIL_PUMP`, `VEHICLE_PAINT_TOOL`, `VEHICLE_LOCKPICK_TOOL`.
  - Арест и связывание: `ARREST_START` (наручники/стяжки), `ARREST_END` (ключ от наручников).
  - Прочее: `SUPPLY`, `CLOUD`.

**Основные возможности:**
- Маршрутизация создания наследников класса `Useable` в `PlayerEquipment` (например, `UseableGun`, `UseableMelee`, `UseableConsumeable`, `UseableBarricade`, `UseableStructure`).
- Ограничение слотов экипировки в `PlayerClothing`.

**Что можно читать и менять:**
- Значения `EItemType`.

**Неочевидные / полезные фичи:**
- Тип предмета жестко связывает ассет с его логическим скриптом взаимодействия: например, тип `VEHICLE_LOCKPICK_TOOL` автоматически запускает механику взлома чужого запертого транспорта при клике ЛКМ.

**Рекомендуемые методы:**
- Использовать как ключевой классификатор при фильтрации и валидации предметов.

**Ограничения:**
- Корневой enum архитектуры предметов игры.
