### BarricadeManager

**Кратко:**  
Центральный серверный менеджер всей подсистемы строительства и баррикад в игре. Управляет региональной сеткой чанков (`BarricadeRegion[,]`), установкой на транспорт (`VehicleBarricadeRegion`), сетевой репликацией по пакетам, нанесением урона, починкой, таймерами распада (Decay) и сохранением баз на диск.

**Что хранит:**
- Двумерный массив чанков карты: `regions: BarricadeRegion[,]` (размер `Regions.WORLD_SIZE x Regions.WORLD_SIZE`).
- Список построек на машинах: `internalVehicleRegions: List<VehicleBarricadeRegion>`.
- Пул игровых объектов префабов построек (`pool: Dictionary<int, Stack<GameObject>>`).
- Глобальные события и делегаты:
  - `onDeployBarricadeRequested`: запрос игрока на установку постройки.
  - `onDamageBarricadeRequested`: запрос на нанесение урона баррикаде.
  - `onBarricadeSpawned`: событие успешного появления баррикады.
  - `onModifySignRequested`: редактирование текста таблички.
  - `onOpenStorageRequested`: попытка открытия хранилища игроком.
  - `onTransformRequested`: запрос на перемещение постройки в режиме Workzone / плагинами.
- Версию сохранений построек (`SAVEDATA_VERSION = 19`).
- Сетевые методы RPC: `SendDestroyBarricade`, `SendClearRegionBarricades`, `SendSingleBarricade`, `SendMultipleBarricades`.

**Основные возможности:**
- Размещение построек на земле (`dropNonPlantedBarricade`) и на машинах (`dropPlantedBarricade`).
- Нанесение урона баррикадам на сервере с учетом брони и владельца: `damage(Transform, float, float, bool, CSteamID, EDamageOrigin)`.
- Восстановление прочности баррикады: `repair(Transform, float, float, CSteamID)`.
- Уничтожение баррикады в мире с дропом лута и сетевым оповещением: `destroyBarricade(BarricadeRegion, byte, byte, ushort, uint)`.
- Массовое удаление в сфере: `DestroyBarricadesInSphere(Vector3, float, bool, bool)`.
- Очистка построек на транспорте (`clearPlants(Transform)`) и обрезка построек за пределами габаритов кузова (`trimPlant`).
- Сохранение и загрузка построек при рестарте сервера (`save()`, `load()`).
- Потоковая отправка чанков баррикад подключившимся клиентам пачками (`SendMultipleBarricades`).

**Что можно читать и менять:**
- Статический инстанс: `BarricadeManager.instance`.
- Сетка регионов: `BarricadeManager.regions`.
- Серверные вызовы:
  - `BarricadeManager.damage(...)` — нанесение урона постройке.
  - `BarricadeManager.repair(...)` — починка.
  - `BarricadeManager.dropBarricade(...)` — программный спавн постройки на сервере.
- События: подписка на `onDeployBarricadeRequested`, `onDamageBarricadeRequested`, `onOpenStorageRequested`, `onBarricadeSpawned`.

**Неочевидные / полезные фичи:**
- В событии `onDeployBarricadeRequested` плагины могут изменять целевую позицию, поворот или полностью отменять установку (`shouldAllow = false`), реализуя приватные зоны и защиту спавна.
- В событии `onDamageBarricadeRequested` можно перехватывать и блокировать рейд баз (например, делать базы неуязвимыми в определенные часы).
- Имеет встроенный пул объектов (`pool`), снижающий лаги при массовом спавне и разрушении построек.
- Поддерживает установку баррикад прямо на движущиеся автомобили и поезда с локальным позиционированием.
- При удалении машины автоматически удаляет все прикрепленные к ней постройки.

**Рекомендуемые методы:**
- Нанесение серверного урона: `BarricadeManager.damage(...)`.
- Спавн постройки на сервере: `BarricadeManager.dropBarricade(barricade, parent, point, rotation, owner, group)`.
- Поиск постройки по Transform: `BarricadeManager.findBarricadeByRootTransform(...)`.

**Ограничения:**
- Полноценная логика спавна, сохранения, урона и проверок прав выполняется исключительно на сервере (`Provider.isServer`).
