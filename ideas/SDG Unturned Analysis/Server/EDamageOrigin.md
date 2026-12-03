### EDamageOrigin

**Кратко:**  
Центральное серверное перечисление точных источников урона, наносимого постройкам, баррикадам, машинам и объектам карты.

**Что хранит:**
- Источники повреждений:
  - Существа и боссы: `Mega_Zombie_Boulder`, `Zombie_Swipe`, `Zombie_Electric_Shock`, `Zombie_Stomp`, `Zombie_Fire_Breath`, `Radioactive_Zombie_Explosion`, `Flamable_Zombie_Explosion`, `Animal_Attack`.
  - Транспорт: `Vehicle_Bumper`, `Vehicle_Collision_Self_Damage`, `VehicleDecay`, `Vehicle_Explosion`.
  - Взрывчатка: `Grenade_Explosion`, `Rocket_Explosion`, `Charge_Explosion`, `Trap_Explosion`, `Bullet_Explosion`, `Food_Explosion`, `ExplosionSpawnerComponent`.
  - Игроки и оружие: `Punch`, `Useable_Melee`, `Useable_Gun`, `Sentry`.
  - Механики и окружение: `Horde_Beacon_Self_Destruct`, `Trap_Wear_And_Tear`, `Carepackage_Timeout`, `Plant_Harvested`, `Charge_Self_Destruct`, `Kill_Volume`, `Lightning`, `Unknown`.

**Основные возможности:**
- Передается в серверные делегаты `DamageBarricadeRequestHandler`, `DamageStructureRequestHandler`, `DamageVehicleRequestHandler`, `DamageResourceRequestHandler`, `DamageObjectRequestHandler`.
- Позволяет плагинам безошибочно определять тип атаки (например, отличать взрыв боевого C4 от случайного наезда машины или удара зомби).

**Что можно читать и менять:**
- Значения `EDamageOrigin`.

**Неочевидные / полезные фичи:**
- Дает возможность выборочно разрешать или запрещать определенные типы урона постройкам (например, отключить урон базам от зомби и вертолетных пропеллеров, но оставить урон от взрывчатки C4).

**Рекомендуемые методы:**
- Использовать как ключевой фильтр в системах анти-рейда и защиты территорий.

**Ограничения:**
- Серверный enum источника урона.
