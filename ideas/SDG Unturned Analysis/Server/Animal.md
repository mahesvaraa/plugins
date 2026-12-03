### Animal

**Кратко:**  
Основной игровой класс сущности животного. Управляет искусственным интеллектом, стайным поведением (`PackInfo`), навигацией, здоровьем, атаками, получением урона и синхронизацией состояния по сети.

**Что хранит:**
- Параметры здоровья (`health`), статус смерти (`isDead`) и индекс в глобальном списке животных (`index`).
- Ссылку на ассет конфигурации (`asset`: `AnimalAsset`).
- Ссылку на стаю (`pack`: `PackInfo`) и цель атаки (`currentTargetPlayer`: `Player`).
- Вектор рэгдолла при смерти (`ragdoll`: `Vector3`).
- Компоненты Unity: `CharacterController`, `Animation`, `Transform` скелета, рендереры.
- Буфер сетевых снапшотов позиции и угла поворота (`nsb`: `NetworkSnapshotBuffer<YawSnapshotInfo>`).
- Флаги состояний: движение, бег, блуждание (`isWandering`), паника/бегство (`_isFleeing`), атака (`isAttacking`), застревание (`isStuck`).

**Основные возможности:**
- ИИ блуждания и координация со стаей: животные держатся около среднего центра стаи (`getAverageAnimalPoint`) и согласовывают угол движения.
- Реакция на угрозы: бегство от точки шума/игрока (`alertRunAwayFromPoint`) для мирных животных или агрессия и преследование (`alertPlayer`) для хищников.
- Нанесение и получение урона (`askDamage`), вычисление убийства, выдача опыта и регистрация прогресса квестов у игроков (`trackAnimalKill`).
- Проигрывание анимаций еды, оглядывания, испуга (`PlayStartleAnimation`) и атак (`askAttack`) со звуками рычания.
- Дроп лута (кожи, мяса и кастомных наград) через `AnimalManager.dropLoot`.
- Реализация интерфейса `IExplosionDamageable` для получения урона от взрывов с расчетом дистанции и зоны поражения.

**Что можно читать и менять:**
- Доступны для чтения: `health`, `isDead`, `isHunting`, `isFleeing`, `target`, `asset`, `pack`, `currentTargetPlayer`.
- Изменение здоровья и нанесение урона выполняется через `askDamage(...)`.
- Управление целью и поведением через `alertPlayer(...)`, `alertRunAwayFromPoint(...)`, `alertGoToPoint(...)`.
- Воскрешение на заданной позиции через `sendRevive(Vector3 position, float angle)`.

**Неочевидные / полезные фичи:**
- Поддерживает вариации анимации испуга (`startleAnimVariantsCount`) и атаки (`attackAnimVariantsCount`).
- Автоматически синхронизирует испуг и атаки по сети через `AnimalManager.sendAnimalStartle` и `AnimalManager.sendAnimalAttack`.
- При вызове паники/тревоги флаг `sendToPack: true` передаёт тревогу всем сородичам в стае.
- Проверяет безопасность точки перемещения (`checkTargetValid`), избегая ухода под воду (`WaterUtility.isPointUnderwater`) и за границы карты (`LevelGround`).
- На выделенном сервере отключает лишние анимации, если у ассета не выставлен флаг `shouldPlayAnimsOnDedicatedServer`.

**Рекомендуемые методы:**
- Нанесение серверного урона: `askDamage(amount, newRagdoll, out kill, out xp, trackKill, dropLoot, ragdollEffect)`.
- Сброс агрессии и воскрешение: `sendRevive(position, angle)`.
- Вызов тревоги: `alertPlayer(player, sendToPack)` или `alertRunAwayFromPoint(point, sendToPack)`.

**Ограничения:**
- Полноценная логика ИИ, поиск пути, нанесение урона и спавн лута выполняются исключительно на сервере.
- Клиентская сторона только интерполирует координаты через `NetworkSnapshotBuffer` и проигрывает анимации/звуки по сетевым командам.
