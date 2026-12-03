### ExplosionDamageParameters

**Кратко:**  
Внутренняя серверная структура параметров проверки препятствий и фильтрации целей взрывной волны (`DamageTool.explode`).

**Что хранит:**
- Параметры видимости и масок:
  - `closestPoint: Vector3` — точка контакта.
  - `obstructionMask: int` — маска физических слоев, блокирующих взрывную волну.
  - `kills: List<EPlayerKill>` — список совершенных убийств.
  - `xp: uint` — накопленный опыт за уничтожение целей.
- Флаги поражаемых категорий объектов:
  - `shouldAffectStructures: bool`, `shouldAffectBarricades: bool`.
  - `shouldAffectPlayers: bool`, `canDealPlayerDamage: bool`.
  - `shouldAffectZombies: bool`, `shouldAffectAnimals: bool`.
  - `shouldAffectVehicles: bool`, `shouldAffectTrees: bool`, `shouldAffectObjects: bool`.

**Основные возможности:**
- Тест прямой видимости цели от центра детонации:
  `internal bool LineOfSightTest(Vector3 explosionCenter, Vector3 direction, float distance, out RaycastHit hit)`
  - Исключает урон целям, находящимся за сплошными бетонными стенами или рельефом местности.

**Что можно читать и менять:**
- Поля структуры и метод `LineOfSightTest`.

**Неочевидные / полезные фичи:**
- В расчете луча используется отступ `MIN_LINE_OF_SIGHT_DISTANCE = 0.01f`, чтобы луч не сталкивался с коллайдером самого источника взрыва.

**Рекомендуемые методы:**
- Внутренний компонент физического конвейера урона.

**Ограничения:**
- Структура данных (struct).
