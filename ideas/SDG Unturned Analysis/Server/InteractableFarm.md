### InteractableFarm

**Кратко:**  
Ключевой серверный компонент агрокультуры и грядок (Farming), управляющий временем созревания растений, поливом дождем, сбором урожая с навыком фермерства и репликацией 3D-модели роста.

**Что хранит:**
- Состояние роста:
  - `_planted: uint` — сетевой таймстамп времени посадки в секундах (`Provider.time`).
  - `farmAsset: ItemFarmAsset` — ассет растения (время роста `growth`, получаемый предмет `grow`, опыт `harvestRewardExperience`, флаг `canFertilize`).
  - `_isModelGrown: bool` — состояние визуальной модели: росток (`"Foliage_0"`) или созревшее растение (`"Foliage_1"`).
- Сетевые RPC:
  - `SendPlanted: ClientInstanceMethod<uint>`, `SendHarvestRequest: ServerInstanceMethod`.
- Событие:
  - `OnHarvestRequested_Global: HarvestRequestHandler(farm, player, ref shouldAllow)`.

**Основные возможности:**
- Валидация созревания:
  - `IsFullyGrown: bool` — проверяет истечение необходимого времени `Provider.time - planted >= growth`.
- Влияние дождя на рост:
  - Метод `onRainUpdated` отслеживает мелкий дождь `ELightingRain.POST_DRIZZLE`.
  - Если растение находится под открытым небом (нет крыши над головой: `Physics.Raycast(Vector3.up, 32f, BLOCK_WIND)`), таймер посадки сбрасывается в `1u`, что мгновенно завершает созревание культуры.
- Сбор урожая (Серверный RPC `ReceiveHarvestRequest`):
  - Проверка расстояния (до 20м), жизни игрока и флага `checkFarm()` (`IsFullyGrown`).
  - Проверка права сбора через внешние плагины `onHarvestPlantRequested` и эвент `OnHarvestRequested_Global`.
  - Выдача лута: предмет `farmAsset.grow` помещается прямо в инвентарь `forceAddItem`.
  - Навык фермерства (Agriculture Mastery): если `isAffectedByAgricultureSkill`, игрок имеет шанс получить вторую единицу урожая бесплатно на основе шанса `player.skills.mastery(2, 5)`.
  - Начисление очков опыта `harvestRewardExperience`, обновление статистики `FOUND_PLANTS` и самоуничтожение созревшего куста через `BarricadeManager.damage(2f, EDamageOrigin.Plant_Harvested)`.

**Что можно читать и менять:**
- Свойства: `planted`, `growth`, `grow`, `IsFullyGrown`, `canFertilize`.
- Методы: `updatePlanted(newPlanted)`, `ClientHarvest()`.
- Подписка на событие `OnHarvestRequested_Global`.

**Неочевидные / полезные фичи:**
- Поддерживает спавн-таблицы: если у ассета растения `grow == 0`, то выпадение предмета берется из таблицы `growSpawnTableGuid`, позволяя собирать редкие семена или случайные плоды.

**Рекомендуемые методы:**
- Использовать для плагинов авто-ферм, ускорения роста и защиты урожая от воровства.

**Ограничения:**
- Серверный компонент жизненного цикла растений.
