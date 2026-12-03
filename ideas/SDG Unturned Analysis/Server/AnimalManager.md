### AnimalManager

**Кратко:**  
Центральный серверный и клиентский синглтон-менеджер популяции животных. Отвечает за их спавн, респавн, симуляцию тиков ИИ, распределение по стаям (`PackInfo`), генерацию лута и сетевую синхронизацию через современные RPC `ClientStaticMethod`.

**Что хранит:**
- Статический экземпляр синглтона (`manager`).
- Глобальный список всех животных на сервере/клиенте (`animals`: `List<Animal>`).
- Список активных стай (`packs`: `List<PackInfo>`).
- Список тикающих животных для оптимизированного распределения нагрузки (`tickingAnimals`).
- Ссылки на сетевые RPC методы: `SendAnimalAlive`, `SendAnimalDead`, `SendAnimalStates`, `SendAnimalStartle`, `SendAnimalAttack`, `SendAnimalPanic`, `SendMultipleAnimals`, `SendSingleAnimal`.
- Счетчики тиков и последовательностей пакетов (`seq`, `updates`, `tickIndex`, `lastTick`).

**Основные возможности:**
- Спавн животных в мире по ID с проверкой земли рейкастом (`spawnAnimal(ushort id, Vector3 point, Quaternion angle)`).
- Выдача/спавн животного перед игроком для админ-команд (`giveAnimal(Player player, ushort id)`).
- Сбор животных в заданном радиусе без лишних аллокаций памяти (`getAnimalsInRadius`).
- Генерация и сброс лута (мясо, шкуры, предметы из таблицы наград) при смерти животного (`dropLoot(Animal animal)`).
- Оповещение клиентов о событиях: воскрешение (`sendAnimalAlive`), смерть и рэгдолл (`sendAnimalDead`), анимация испуга (`sendAnimalStartle`), атака (`sendAnimalAttack`), панический вопль (`sendAnimalPanic`).
- Батчевая отправка снапшотов состояний всех животных подключенным игрокам (`sendAnimalStates`).
- Автоматический респавн погибших животных по таймеру с учетом лимитов карты (`respawnAnimals`).
- Сохранение и загрузка состояния животных при сохранении сервера (`save`, `load`).

**Что можно читать и менять:**
- Статические списки: `AnimalManager.animals`, `AnimalManager.packs`, `AnimalManager.tickingAnimals`.
- Лимит популяции для текущего размера карты: `AnimalManager.maxInstances`.
- Спавн: `AnimalManager.spawnAnimal(...)` и `AnimalManager.giveAnimal(...)`.
- Поиск: `AnimalManager.getAnimalsInRadius(position, sqrRadius, resultList)`.
- Дроп лута: `AnimalManager.dropLoot(animal)`.

**Неочевидные / полезные фичи:**
- Оптимизация спавна: если в пуле есть мертвое животное того же ID, метод `spawnAnimal` не создает новый `GameObject`, а воскрешает и телепортирует уже существующее (`sendRevive`), снижая фрагментацию памяти.
- Ограничение популяции животных жестко масштабируется в зависимости от размера карты (`ELevelSize.TINY` .. `INSANE`) через конфиг сервера `Provider.modeConfigData.Animals`.
- Для сетевой оптимизации отправка состояний животных разделена по регионам видимости игроков и использует компактную бинарную упаковку NetPak.
- Падение лута учитывает прокачку навыка готовки/выживания игрока, а также спавнит мясо прямо в мир через `ItemManager.dropItem`.

**Рекомендуемые методы:**
- Для спавна: `AnimalManager.spawnAnimal(ushort id, Vector3 point, Quaternion angle)`.
- Для админ-спавна перед игроком: `AnimalManager.giveAnimal(player, id)`.
- Для поиска рядом с точкой: `AnimalManager.getAnimalsInRadius(center, sqrRadius, list)`.
- Для кастомной обработки лута: `AnimalManager.dropLoot(animal)`.

**Ограничения:**
- Полноценная логика спавна, сохранения и тиков ИИ работает только на сервере (`Provider.isServer`).
- На клиенте `AnimalManager` хранит список животных исключительно для интерполяции позиций и визуализации рэгдоллов/анимаций, получаемых по RPC.
