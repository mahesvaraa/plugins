### InteractableCharge

**Кратко:**  
Серверный компонент управляемой дистанционной взрывчатки (C4 / Breaching Charge / Demolition Charge), отвечающий за детонацию, визуальную подсветку целей на детонаторе и разрушение стен.

**Что хранит:**
- Владельцы:
  - `owner: ulong`, `group: ulong` — идентификаторы установившего взрывчатку игрока.
- Параметры взрыва (из `ItemChargeAsset`):
  - `range2: float` — радиус поражения.
  - `playerDamage`, `zombieDamage`, `animalDamage`.
  - `barricadeDamage`, `structureDamage`, `vehicleDamage`, `resourceDamage`, `objectDamage`.
  - `detonationEffectGuid: Guid`, `explosionLaunchSpeed: float`.
- Подсветка детонатора:
  - `isSelected: bool`, `isTargeted: bool`, `highlighter: Highlighter`.

**Основные возможности:**
- Дистанционный подрыв:
  `Detonate(Player instigatingPlayer)`
  - Спавнит надежный сетевой визуальный спецэффект `EffectManager.triggerEffect(parameters)` в радиусе `LARGE`.
  - Рассчитывает радиусный урон по всем сущностям через `DamageTool.explode` с причиной `EDeathCause.CHARGE` и источником `EDamageOrigin.Charge_Explosion`.
  - Начисляет статистику фрагов игроку: `instigatingPlayer.sendStat(item)`.
  - Наносит гарантированный урон самому заряду для его уничтожения (`BarricadeManager.damage`).
- Подсветка целей для детонатора:
  - Управление состояниями: `select()`, `deselect()`, `target()`, `untarget()`.
  - Динамическая смена цветов обводки через `Highlighter`:
    - Зеленый / Циан: заряд выбран детонатором.
    - Желтый: заряд находится под прицелом.
    - Красный: базовое выделение.

**Что можно читать и менять:**
- Поля урона и радиуса.
- Методы: `Detonate(Player)`, `detonate(CSteamID)`, `highlight()`, `unhighlight()`.

**Неочевидные / полезные фичи:**
- Передает в параметры взрыва рэгдолл-эффект экипировки игрока (`instigatingPlayer.equipment.getUseableRagdollEffect()`), благодаря чему при подрыве персонажей кастомными зарядами могут срабатывать особые эффекты расчленения или улетания тел.

**Рекомендуемые методы:**
- Использовать как основу для любых дистанционно взрываемых мин, зарядов C4 и рейдового снаряжения.

**Ограничения:**
- Серверная логика детонации.
