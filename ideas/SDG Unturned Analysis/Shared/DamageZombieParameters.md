### DamageZombieParameters

**Кратко:**  
Центральная структура комплексных параметров нанесения урона зомби для серверного метода `DamageTool.damageZombie`.

**Что хранит:**
- Целевой зомби: `zombie: Zombie`.
- Вектор направления удара: `direction: Vector3`.
- Базовый урон: `damage: float`.
- Учет военной каски/брони зомби: `respectArmor: bool`.
- Учет серверного множителя брони сложности: `applyGlobalArmorMultiplier: bool`.
- Разрешение критического удара в спину (бэкстаб): `allowBackstab: bool`.
- Пораженная конечность: `limb: ELimb`.
- Множитель урона: `times: float`.
- Принудительное оглушение: `zombieStunOverride: EZombieStunOverride`.
- Эффект рэгдолла: `ragdollEffect: ERagdollEffect`.
- Множитель импульса рэгдолла: `RagdollForceMultiplier: float` (по умолчанию 1.0f).
- Виновник/источник атаки: `instigator: object`.
- Точка агро/тревоги для орды: `AlertPosition: Vector3?`.

**Основные возможности:**
- Фабричное создание структуры: `make(zombie, direction, multiplier, limb)`.
- Фабрика мгновенного уничтожения: `makeInstakill(zombie)`.
- Поддержка легаси-параметра брони: свойство `legacyArmor`.

**Что можно читать и менять:**
- Все публичные поля структуры.
- Свойства: `legacyArmor`, `RagdollForceMultiplier`, `AlertPosition`.

**Неочевидные / полезные фичи:**
- Если задан `AlertPosition`, при попадании зомби вызывает метод `zombie.alert` в режиме тревоги (`startle: true`), агрируя ближайшую орду на позицию стрелка.
- `RagdollForceMultiplier` позволяет делать отлетающие на десятки метров тела зомби при выстрелах из тяжелых дробовиков или крупнокалиберных винтовок.

**Рекомендуемые методы:**
- Использовать для программного нанесения урона зомби на сервере.

**Ограничения:**
- Структура значения (struct).
