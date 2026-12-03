### DamageTool

**Кратко:**  
Центральный серверный фасад боевой системы Unturned. Отвечает за идентификацию пораженных частей тела, расчет брони, нанесение урона всем игровым сущностям, физические сферические взрывы и сетевую трансляцию декалей/эффектов попаданий.

**Что хранит:**
- Серверные делегаты перехвата урона:
  - `damagePlayerRequested: DamagePlayerHandler`
  - `damageZombieRequested: DamageZombieHandler`
  - `damageAnimalRequested: DamageAnimalHandler`
  - `onPlayerAllowedToDamagePlayer: PlayerAllowedToDamagePlayerHandler`
- Ссылки на базовые визуальные эффекты плоти: `FleshDynamicRef` (красная кровь), `AlienDynamicRef` (зеленая кровь пришельцев).
- Внутренний пул данных оптимизации взрывов: `explosionDataPool`, `explosionColliders: Collider[256]`.

**Основные возможности:**
- **Идентификация целей и частей тела по трансформам коллайдеров:**
  - `getLimb(Transform limb): ELimb` — распознает кости скелета (`LEFT_FOOT`, `SKULL`, `SPINE` и т.д.).
  - `getPlayer`, `getZombie`, `getAnimal`, `getVehicle`.
  - Поиск корневых сущностей: `getBarricadeRootTransform`, `getStructureRootTransform`, `getResourceRootTransform`.
- **Нанесение урона (`Provider.isServer`):**
  - `damagePlayer(DamagePlayerParameters, out EPlayerKill)` — расчет урона с учетом брони шлемов/жилетов, скиллов выживания, наложение кровотечения, переломов, спавн рэгдолла и регистрация убийства.
  - `damageZombie(DamageZombieParameters, out EPlayerKill)` — урон зомби с бэкстабом (x2/x3 урон в спину), оглушением и привлечением орды.
  - `damageAnimal(DamageAnimalParameters, out EPlayerKill)` — урон животным и агро ИИ.
- **Масштабные взрывы (`explode`):**
  - Сферический опрос `Physics.OverlapSphereNonAlloc`.
  - Урон по радиусу с линейным затуханием: игроки, зомби, животные, транспорт, баррикады, постройки, деревья и объекты карты.
- **Сетевая синхронизация эффектов:**
  - `ServerSpawnBulletImpact` / `ServerSpawnLegacyImpact` — широковещательный RPC вызов клиентам для спавна искр, дырок от пуль и брызг крови.

**Что можно читать и менять:**
- События: `damagePlayerRequested`, `damageZombieRequested`, `damageAnimalRequested`, `onPlayerAllowedToDamagePlayer`.
- Методы: `damagePlayer`, `damageZombie`, `damageAnimal`, `explode`, `getLimb`, `getPlayer`, `getZombie`, `getAnimal`, `getVehicle`.

**Неочевидные / полезные фичи:**
- Событие `onPlayerAllowedToDamagePlayer` позволяет плагинам реализовывать клановые системы или альянсы (Friendly Fire): если `isAllowed = false`, урон между соклановцами полностью блокируется.
- При попадании в конечности метод `getLimb` проверяет теги `"Player"`, `"Enemy"`, `"Zombie"`, `"Animal"`, предотвращая ложные срабатывания на обычной геометрии.

**Рекомендуемые методы:**
- Использовать как единую точку входа для любого боевого взаимодействия на сервере.

**Ограничения:**
- Методы нанесения урона требуют исполнения на сервере (`Provider.isServer`).
