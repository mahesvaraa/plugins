### ExplosionSpawner

**Кратко:**  
Серверный Unity-компонент для создания взрывов через события Unity Events в ассетах и объектах карты без необходимости использования тяжелых скриптов ракет или гранат.

**Что хранит:**
- Инспекторные параметры взрыва:
  - `DamageRadius: float` — радиус зоны поражения.
  - `Cause: EDeathCause = EDeathCause.GRENADE` — причина смерти жертв.
  - `DamageType: EExplosionDamageType` — тип взрыва (обычный, зажигательный и др.).
  - `AlertRadiusOverride: float = -1f` — переопределение радиуса тревоги зомби.
  - `PlayImpactEffects: bool = true` — воспроизведение эффектов крови/сколов.
  - `PenetrateBuildables: bool = true` — пробивание баррикад и стен.
  - Раздельный урон: `PlayerDamage`, `ZombieDamage`, `AnimalDamage`, `BarricadeDamage`, `StructureDamage`, `VehicleDamage`, `ResourceDamage`, `ObjectDamage`.
  - `LaunchSpeed: float` — скорость отбрасывания игроков взрывной волной.

**Основные возможности:**
- Метод вызова детонации:
  `public void Explode()`
  - Проверяет `Provider.isServer` и отсутствие предзагрузки эффектов.
  - Собирает структуру `ExplosionParameters` и инициирует взрыв через `DamageTool.explode`.
  - Присваивает источнику `EDamageOrigin.ExplosionSpawnerComponent`.

**Что можно читать и менять:**
- Публичные поля компонента в инспекторе Unity.
- Вызов метода: `spawner.Explode()`.

**Неочевидные / полезные фичи:**
- Идеально подходит для создания ловушек, интерактивных бочек с горючим, артиллерийских ударов на ивентах и мин в кастомных модах уровней через стандартный механизм `UnityEvent`.

**Рекомендуемые методы:**
- Использовать вместо устаревших скриптов `Grenade` и `Rocket` для нанесения сферического урона окружению.

**Ограничения:**
- Выполняется строго на сервере (`Provider.isServer`).
