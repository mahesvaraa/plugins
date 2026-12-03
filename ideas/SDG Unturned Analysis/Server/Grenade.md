### Grenade

**Кратко:**  
Ключевой серверный компонент метательной взрывчатки и гранат (`IExplodableThrowable`), управляющий таймером запала, нанесением урона по всем типам сущностей через `DamageTool.explode` и начислением фрагов.

**Что хранит:**
- Владелец и тайминги:
  - `killer: CSteamID` — SteamID игрока, бросившего гранату (для атрибуции убийств).
  - `fuseLength: float = 2.5f` — длина запала в секундах до детонации (`Invoke("Explode", fuseLength)`).
  - `shouldDestroySelf: bool = true` — уничтожать ли игровой объект после взрыва.
- Радиус и урон:
  - `range: float` — радиус поражения взрывной волны в метрах.
  - `playerDamage: float`, `zombieDamage: float`, `animalDamage: float`.
  - `barricadeDamage: float`, `structureDamage: float`, `vehicleDamage: float`, `resourceDamage: float`, `objectDamage: float`.
  - `explosionLaunchSpeed: float` — импульс отбрасывания игроков и рэгдоллов взрывной волной.
- Визуальные эффекты:
  - `explosionEffectGuid: Guid`, `explosion: ushort` — ассет эффекта взрыва.

**Основные возможности:**
- Взрыв гранаты `Explode()`:
  - Проверяет `Provider.isServer`. На клиентах лишь удаляет объект при `shouldDestroySelf`.
  - Определение владельца: если `killer == CSteamID.Nil`, пытается определить владельца через иерархию родителей `DamageTool.TryFindOwnership(base.transform.parent)`.
  - Вызов серверного алгоритма взрыва:
    `DamageTool.explode(parameters, out var kills)` с причиной смерти `EDeathCause.GRENADE` и источником `EDamageOrigin.Grenade_Explosion`.
  - Спавн сетевого спецэффекта детонации: `EffectManager.triggerEffect(parameters2)` с дальностью `relevantDistance = EffectManager.LARGE`.
  - Начисление очков и фрагов игроку: отправляет статистику убийств `player.sendStat(item)` для каждого погибшего персонажа.
- Реализация интерфейса `IExplodableThrowable`:
  `TryGetOwnership(out ulong ownerUser, out ulong ownerGroup)` — возвращает SteamID бросившего игрока.

**Что можно читать и менять:**
- Поля урона по всем категориям целей, `range`, `fuseLength`, `killer`, `explosionEffectGuid`.
- Метод `Explode()` для принудительного мгновенного подрыва.

**Неочевидные / полезные фичи:**
- Флаг `shouldDestroySelf = false` широко используется моддерами как хак для создания многоразовых стационарных источников радиусного урона (например, мин с задержкой или аномалий) без переписывания системы здоровья.

**Рекомендуемые методы:**
- Использовать на префабах любых метательных гранат, мин с таймером и взрывных ловушек.

**Ограничения:**
- Серверная логика урона выполняется строго при `Provider.isServer`.
