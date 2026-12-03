# Технический план реализации плагина: GlobalStalkerZombie (Свободный зомби-преследователь по всей карте)

> **Цель MVP:** Создать серверный плагин для Unturned (OpenMod + Harmony, **без клиентских модов**), который позволяет по команде заспавнить/назначить **одного зомби-преследователя**, способного выходить за границы навмеша и преследовать выбранного игрока **по всей карте** — оставаясь полностью видимым, анимированным, наносящим урон и убиваемым из оружия.  
> **Проверено по исходникам:** `SmartlyDressedGames/U3-SDK` (`Zombie.cs`, `ZombieManager.cs`, `ZombieRegion.cs`, `NonPathfindingZombieMovementComponent.cs`, `PlayerMovement.cs`, `AlertTool.cs`).

---

## 1. Почему обычные попытки «вытащить зомби за регион» ломаются

При попытке вывести зомби за границы навмеша в Unturned срабатывают **5 конкретных защитных механизмов движка** (именно из-за них зомби становятся либо невидимками с уроном, либо застывшими статуями):

1. **A* Pathfinding (`Zombie.seeker`):** в Steam-билде движение зомби привязано к сетке навмеша. За пределами сетки A* не строит путь и стопорит зомби.
2. **Сброс агра в `Zombie.tick()`:**
   ```csharp
   else if (player.movement.nav == 255 || (player.stance.stance == EPlayerStance.SWIM && ...))
   {
       leave(true);
       return; // <-- выкидывает из tick() ДО движения и атаки!
   }
   ```
   Как только цель выходит из навмеша (`player.movement.nav == 255`), зомби немедленно бросает погоню.
3. **Засыпание региона (`ZombieManager.regionsWithPlayers`):**
   Серверный `Zombie.OnUpdate()` (единственное место, где выставляются `zombie.isUpdated = true` и `zombieRegion.updates++`) выполняется **только** для регионов из `ZombieManager.regionsWithPlayers`. Как только в оригинальной коробке региона нет игроков (`PlayerCountInRegion == 0`), сервер перестаёт обновлять координаты зомби — клиент больше не получает `SendZombieStates`.
4. **Фильтрация получателей в `ZombieManager.GatherRemoteClientConnections(byte bound)`:**
   Все пакеты зомби (`SendZombieStates`, `SendZombieAlive`, `SendZombieAttack`, `SendZombieDead`, `SendZombieStartle`) сервер отправляет **только** клиентам с `client.player.movement.bound == bound`. Игрок вне региона не получает пакеты вообще.
5. **Выгрузка на клиенте (`ZombieManager.onBoundUpdated`):**
   Клиент хранит модели зомби по регионам (`regions[reference].isNetworked`). Если клиенту никогда не присылали `SendZombies` для `reference` — зомби невидим. А если игрок физически зашёл в коробку `bound == reference` и вышел из неё — клиент локально вызывает `regions[oldBound].destroy()` и сбрасывает `isNetworked = false`.

**Хорошая новость из исходников клиента:**  
Ни `ReceiveZombies`, ни `ReceiveZombieStates` на клиенте **не проверяют**, находится ли координата `Vector3 position` внутри границ региона и совпадает ли `reference` с текущим `localPlayer.movement.bound`! Поэтому закрыв все 5 пунктов на сервере, ванильный клиент идеально рендерит и анимирует зомби в любой точке карты.

---

## 2. Структура проекта

```text
GlobalStalkerZombie/
├── GlobalStalkerZombie.csproj
├── openmod.plugin.yaml
├── config.yaml
├── GlobalStalkerZombiePlugin.cs          # Инициализация OpenMod, Harmony, подписки на события
├── Components/
│   ├── FreeRoamZombieMovement.cs         # Реализация IUnturnedPathfindingMovementComponentInterface (движение без навмеша)
│   └── StalkerZombieComponent.cs         # Маркер и контроллер конкретного зомби-преследователя
├── Services/
│   ├── StalkerReflectionCache.cs         # Кэш всех FieldInfo / MethodInfo для Zombie, ZombieManager, PlayerMovement
│   └── StalkerZombieManager.cs           # Спавн/назначение преследователя, синхронизация региона с клиентами
├── Patches/
│   └── StalkerZombiePatches.cs           # 4 компактных Harmony-патча (см. раздел 4)
└── Commands/
    └── StalkerCommand.cs                 # /stalker spawn [player] | /stalker stop | /stalker tp | /stalker status
```

---

## 3. Ключевые компоненты и точные сигнатуры U3-SDK

### 3.1. `StalkerReflectionCache.cs` (точные имена полей из U3-SDK)
Все приватные/internal члены кэшируются один раз при старте плагина:

| Класс | Член | Тип | Модификатор | Назначение |
|---|---|---|---|---|
| `Zombie` | `seeker` | `IUnturnedPathfindingMovementComponentInterface` | `private` | Компонент движения зомби |
| `Zombie` | `player` | `Player` | `private` | Текущая цель-игрок |
| `Zombie` | `target` | `Transform` | `private` | Точка, куда бежит `seeker` |
| `Zombie` | `setTicking(bool)` | `MethodInfo` | `private` | Включает/выключает тик в `ZombieManager.tickingZombies` |
| `PlayerMovement` | `_nav` | `byte` | `private` | Бэкинг-поле для свойства `public byte nav => _nav` |
| `ZombieManager` | `manager` | `ZombieManager` | `private static` | Синглтон-инстанс менеджера |
| `ZombieManager` | `regionsWithPlayers` | `HashSet<int>` | `internal static` | Список активных регионов, для которых крутится `Zombie.OnUpdate()` |
| `ZombieManager` | `SendZombiesToPlayer(ITransportConnection, byte)` | `MethodInfo` | `private` | Отправка зомби указанного региона конкретному клиенту |

---

### 3.2. `FreeRoamZombieMovement.cs` (движение по всей карте без навмеша)
Реализует интерфейс `SDG.Unturned.IUnturnedPathfindingMovementComponentInterface` (по мотивам `NonPathfindingZombieMovementComponent.cs` из U3-SDK, но с улучшенной проходимостью по рельефу и препятствиям):

```csharp
using SDG.Unturned;
using UnityEngine;

namespace GlobalStalkerZombie.Components
{
    public class FreeRoamZombieMovement : MonoBehaviour, IUnturnedPathfindingMovementComponentInterface
    {
        public bool CanMove { get; set; } = true;
        public bool CanTurn { get; set; } = true;
        public bool CanSearch { get; set; } = true;
        public float Speed { get; set; } = 6.0f;
        public Transform TargetTransform { get; set; }
        public Vector3 TargetDirection { get; set; }

        private CharacterController m_Controller;
        private float m_VerticalVelocity;

        private void Awake()
        {
            m_Controller = GetComponent<CharacterController>();
        }

        public void Move(float deltaTime)
        {
            if (m_Controller == null || TargetTransform == null)
                return;

            // Поворот к цели (или к TargetDirection при атаке баррикад/игрока)
            Vector3 flatToTarget = TargetTransform.position - transform.position;
            flatToTarget.y = 0f;

            Vector3 desiredDir = flatToTarget.sqrMagnitude > 0.001f
                ? flatToTarget.normalized
                : transform.forward;

            if (!CanMove)
            {
                // Когда зомби бьёт игрока или баррикаду, Zombie.cs ставит CanMove = false, CanTurn = false и задаёт TargetDirection
                if (!CanTurn && TargetDirection.sqrMagnitude > 0.001f)
                {
                    RotateTowards(TargetDirection, deltaTime);
                }
                ApplyGravityOnly(deltaTime);
                return;
            }

            // Простейший объезд деревьев/камней/стен (3 луча веером: прямо, +35°, -35°)
            Vector3 moveDir = ComputeObstacleAvoidanceDirection(desiredDir);

            if (CanTurn)
            {
                TargetDirection = moveDir;
                RotateTowards(moveDir, deltaTime);
            }
            else if (TargetDirection.sqrMagnitude > 0.001f)
            {
                RotateTowards(TargetDirection, deltaTime);
            }

            // Гравитация и авто-подъём на крутые склоны/ступеньки
            if (m_Controller.isGrounded)
            {
                m_VerticalVelocity = -2f;
            }
            else
            {
                m_VerticalVelocity += Physics.gravity.y * 2f * deltaTime;
                m_VerticalVelocity = Mathf.Max(m_VerticalVelocity, -30f);
            }

            Vector3 velocity = moveDir * Speed;
            velocity.y = m_VerticalVelocity;
            m_Controller.Move(velocity * deltaTime);

            // Защита от провала под террейн (LevelGround.getHeight)
            float groundY = LevelGround.getHeight(transform.position);
            if (transform.position.y < groundY - 0.5f)
            {
                Vector3 fixedPos = transform.position;
                fixedPos.y = groundY + 0.1f;
                transform.position = fixedPos;
            }
        }

        private void RotateTowards(Vector3 dir, float deltaTime)
        {
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) return;
            float targetYaw = (Mathf.Rad2Deg * -Mathf.Atan2(dir.z, dir.x)) + 90f;
            float currentYaw = transform.rotation.eulerAngles.y;
            currentYaw = Mathf.MoveTowardsAngle(currentYaw, targetYaw, 720f * deltaTime);
            transform.rotation = Quaternion.Euler(0f, currentYaw, 0f);
        }

        private void ApplyGravityOnly(float deltaTime)
        {
            Vector3 grav = new Vector3(0f, Physics.gravity.y * 2f * deltaTime, 0f);
            m_Controller.Move(grav);
        }

        private Vector3 ComputeObstacleAvoidanceDirection(Vector3 desiredDir)
        {
            Vector3 origin = transform.position + Vector3.up * 0.9f;
            const float checkDist = 1.6f;
            int mask = RayMasks.BLOCK_COLLISION;

            if (!Physics.Raycast(origin, desiredDir, checkDist, mask))
                return desiredDir;

            Vector3 leftDir = Quaternion.Euler(0f, -40f, 0f) * desiredDir;
            bool leftBlocked = Physics.Raycast(origin, leftDir, checkDist, mask);

            Vector3 rightDir = Quaternion.Euler(0f, 40f, 0f) * desiredDir;
            bool rightBlocked = Physics.Raycast(origin, rightDir, checkDist, mask);

            if (!leftBlocked && rightBlocked) return leftDir;
            if (!rightBlocked && leftBlocked) return rightDir;
            if (!leftBlocked) return leftDir;

            // Если зажат спереди и по бокам — идём прямо, чтобы сработал ванильный isStuck + findTargetWhileStuck() (зомби начнёт ломать баррикаду/стену!)
            return desiredDir;
        }
    }
}
```

> **КРИТИЧЕСКАЯ ДЕТАЛЬ при подмене `zombie.seeker`:**  
> В `Zombie.start()` выполняется `seeker.TargetTransform = target;` **только один раз**.  
> Поэтому при замене компонента обязательно:
> 1. Запомнить `var oldSeeker = (IUnturnedPathfindingMovementComponentInterface)SeekerField.GetValue(zombie);`
> 2. Отключить старый компонент: `if (oldSeeker is Behaviour b) b.enabled = false;`
> 3. Создать `var newSeeker = zombie.gameObject.AddComponent<FreeRoamZombieMovement>();`
> 4. **Скопировать `newSeeker.TargetTransform = oldSeeker.TargetTransform;`** (иначе `NullReferenceException` в первом же `Move()`!).
> 5. Записать `SeekerField.SetValue(zombie, newSeeker);`

---

### 3.3. `StalkerZombieComponent.cs` (контроллер преследователя)
Вешается на `GameObject` выбранного `Zombie`:
* Хранит `public Zombie Zombie`, `public CSteamID TargetSteamId`, `public bool IsActive`.
* Хранит ссылку на оригинальный `oldSeeker` (чтобы при `/stalker stop` можно было чисто вернуть зомби в исходное состояние).
* Раз в 0.5 сек проверяет:
  * Если целевой игрок онлайн и жив (`targetPlayer != null && !targetPlayer.life.isDead`):
    * Если зомби потерял цель (`Zombie.player != targetPlayer`), принудительно вызывает `Zombie.alert(targetPlayer)`.
    * Если зомби перестал тикать — вызывает `setTicking(true)`.
  * Если зомби умер (`Zombie.isDead`) — завершает преследование (либо уведомляет менеджера для очистки).

---

## 4. Четыре обязательных Harmony-патча (`StalkerZombiePatches.cs`)

Это сердце плагина — именно эти 4 патча устраняют обе проблемы («невидимки с уроном» и «замерзшие статуи»).

### Патч 1: `Zombie.tick()` — обход проверки `player.movement.nav == 255`
Не нужен хрупкий IL-Transpiler! Используем пару `Prefix` + `Postfix` с передачей `__state`:

```csharp
[HarmonyPatch(typeof(Zombie), nameof(Zombie.tick))]
public static class ZombieTickPatch
{
    public struct NavSpoofState
    {
        public PlayerMovement Movement;
        public byte OriginalNav;
        public bool Spoofed;
    }

    [HarmonyPrefix]
    public static void Prefix(Zombie __instance, out NavSpoofState __state)
    {
        __state = default;
        if (__instance == null) return;

        var stalker = __instance.GetComponent<StalkerZombieComponent>();
        if (stalker == null || !stalker.IsActive) return;

        var targetPlayer = StalkerReflectionCache.GetZombiePlayer(__instance);
        if (targetPlayer?.movement == null) return;

        byte realNav = targetPlayer.movement.nav;
        if (realNav == 255)
        {
            // Временно подменяем _nav на bound зомби только на время выполнения Zombie.tick()
            StalkerReflectionCache.SetPlayerNav(targetPlayer.movement, __instance.bound);
            __state = new NavSpoofState
            {
                Movement = targetPlayer.movement,
                OriginalNav = realNav,
                Spoofed = true
            };
        }
    }

    [HarmonyPostfix]
    public static void Postfix(NavSpoofState __state)
    {
        if (__state.Spoofed && __state.Movement != null)
        {
            // Гарантированно возвращаем реальный _nav = 255
            StalkerReflectionCache.SetPlayerNav(__state.Movement, __state.OriginalNav);
        }
    }
}
```
*Что это даёт:* внутри `Zombie.tick()` зомби не проваливается в `if (player.movement.nav == 255) { leave(true); return; }`, спокойно бежит за игроком по лесам/дорогам, атакует его, ломает баррикады при застревании и при этом сам игрок не получает никаких побочных эффектов от подмены `_nav`!

### Патч 2: `ZombieManager.GatherRemoteClientConnections(byte bound)` — видимость и движение за пределами региона
```csharp
[HarmonyPatch(typeof(ZombieManager), nameof(ZombieManager.GatherRemoteClientConnections), new[] { typeof(byte) })]
public static class GatherClientsPatch
{
    [HarmonyPostfix]
    public static void Postfix(byte bound, ref PooledTransportConnectionList __result)
    {
        if (!StalkerZombieManager.IsStalkerBound(bound))
            return;

        // Добавляем всех клиентов, которым был загружен этот регион (без дубликатов!)
        foreach (var client in Provider.clients)
        {
            if (client?.player == null || client.transportConnection == null) continue;
            if (!StalkerZombieManager.HasClientLoadedBound(client.playerID.steamID, bound)) continue;

            if (!__result.Contains(client.transportConnection))
            {
                __result.Add(client.transportConnection);
            }
        }
    }
}
```
*Что это даёт:* одним патчем чинятся **сразу все сетевые пакеты** для зомби этого региона — `SendZombieStates` (плавное движение), `SendZombieAlive` (респавн), `SendZombieAttack` (анимация удара), `SendZombieStartle` (звуки агра), `SendZombieDead` (рэгдолл смерти).

### Патч 3: Не давать региону «уснуть» (`ZombieManager.regionsWithPlayers`)
```csharp
[HarmonyPatch(typeof(ZombieRegion), nameof(ZombieRegion.PlayerCountInRegion), MethodType.Setter)]
public static class KeepRegionAwakePatch
{
    [HarmonyPostfix]
    public static void Postfix(ZombieRegion __instance)
    {
        if (__instance != null && StalkerZombieManager.IsStalkerBound(__instance.nav))
        {
            StalkerReflectionCache.RegionsWithPlayers?.Add(__instance.nav);
        }
    }
}
```
*(Дополнительно при активации преследователя сразу делать `StalkerReflectionCache.RegionsWithPlayers.Add(stalkerBound)`.)*  
*Что это даёт:* `Zombie.OnUpdate()` продолжает крутиться каждый кадр, выставлять `zombie.isUpdated = true` и инкрементировать `zombieRegion.updates++`, даже если в самой коробке `stalkerBound` нет ни одного игрока.

### Патч 4: Запретить `ZombieManager.teleportZombieBackIntoMap(Zombie)` для преследователя (опционально)
В `Zombie.tick()` раз в 30–60 секунд вызывается проверка `UndergroundAllowlist.IsPositionWithinValidHeight`. Если зомби вдруг сочтут «упавшим» или застрявшим с маяком, сервер может телепортировать его обратно на родную точку спавна в город. Prefix на `ZombieManager.teleportZombieBackIntoMap(Zombie zombie)`: если у зомби активен `StalkerZombieComponent` — вместо телепорта в город поднять его на `LevelGround.getHeight(pos) + 0.2f` и вернуть `false`.

---

## 5. Синхронизация клиентов в `StalkerZombieManager.cs`

Это критический механизм, чтобы клиент игрока **всегда** имел `regions[stalkerBound].isNetworked == true`:

1. **Выбор региона (`stalkerBound`):**
   * Брать регион, у которого есть зомби (`ZombieManager.regions[i].zombies.Count > 0`), например, регион с наименьшим количеством зомби или настраиваемый индекс из `config.yaml` (по умолчанию `0`).
   * Хранить `HashSet<ulong> m_LoadedClients` — список SteamID игроков, которым сервер отправил `SendZombiesToPlayer(conn, stalkerBound)`.

2. **Отправка региона клиенту (`EnsureRegionSyncedForAllClients`):**
   * При активации преследователя: пробежать по всем `Provider.clients`. Если у клиента `client.player.movement.bound != stalkerBound` и его ещё нет в `m_LoadedClients`:
     * Вызвать `StalkerReflectionCache.SendZombiesToPlayer(client.transportConnection, stalkerBound)`.
     * Добавить `client.playerID.steamID` в `m_LoadedClients`.
   * При подключении нового игрока (`Provider.onEnemyConnected`): через `UniTask.Delay(1000)` (после загрузки уровня) выполнить ту же проверку и отправить `stalkerBound`, если активен преследователь.
   * При отключении игрока (`Provider.onEnemyDisconnected`): удалить его из `m_LoadedClients`.

3. **Обработка выхода игрока из коробки `stalkerBound` (`player.movement.onBoundUpdated`):**
   * Подписаться на `player.movement.onBoundUpdated` для всех игроков.
   * Если `oldBound == stalkerBound` (игрок физически вышел из коробки `stalkerBound`!):
     * Именно в этот момент клиент Unturned локально вызвал `regions[stalkerBound].destroy()` и поставил `isNetworked = false`!
     * Удаляем игрока из `m_LoadedClients`.
     * Если преследователь активен — ждём 1–2 кадра (`await UniTask.DelayFrame(2)` в main thread) и повторно вызываем `SendZombiesToPlayer(player.channel.owner.transportConnection, stalkerBound)`, снова добавляя игрока в `m_LoadedClients`.

4. **Активация 1 зомби-преследователя (`SpawnStalkerAsync(Player targetPlayer)`):**
   1. Переключиться в main thread (`await UniTask.SwitchToMainThread()`).
   2. Выбрать `byte stalkerBound` и одного `Zombie` из `ZombieManager.regions[stalkerBound].zombies` (лучше сначала искать мёртвого зомби `z.isDead`, чтобы не дёргать живых в городе; если все живы — взять первого свободного).
   3. Пометить `stalkerBound` активным, добавить `stalkerBound` в `ZombieManager.regionsWithPlayers`.
   4. Вызвать `EnsureRegionSyncedForAllClients()` — все клиенты теперь знают про `regions[stalkerBound]`.
   5. Рассчитать точку спавна: например, в 20 метрах позади `targetPlayer`, с высотой `LevelGround.getHeight(spawnPos) + 0.1f`.
   6. Подменить `zombie.seeker` на `FreeRoamZombieMovement` (скопировав `TargetTransform`!).
   7. Если зомби был мёртв — воскресить его на `spawnPos` через стандартный:
      ```csharp
      ZombieManager.sendZombieAlive(
          zombie,
          zombie.type,
          (byte)EZombieSpeciality.NORMAL, // или SPRINTER / MEGA из конфига
          zombie.shirt, zombie.pants, zombie.hat, zombie.gear,
          spawnPos,
          MeasurementTool.angleToByte(0f)
      );
      ```
      Если зомби был жив — телепортировать его в `spawnPos` (`zombie.transform.position = spawnPos`), сбросить `CharacterController` (выкл/вкл на мгновение при телепорте!) и принудительно пометить обновление (`zombie.isUpdated = true; region.updates++;`).
   8. Повесить `StalkerZombieComponent`, привязать к `targetPlayer`.
   9. Вызвать `zombie.alert(targetPlayer)` и `StalkerReflectionCache.SetTicking(zombie, true)`.

---

## 6. Команды для тестирования (`StalkerCommand.cs`)

* `/stalker spawn [ник]` — спавнит 1 зомби-преследователя в 20 м от указанного игрока (или от себя), который начинает погоню по всей карте.
* `/stalker stop` — останавливает преследователя, убивает/возвращает его в исходное состояние и очищает `StalkerZombieComponent`.
* `/stalker tp` — телепортирует вызвавшего админа к текущему преследователю (для отладки).
* `/stalker status` — выводит в чат диагностику: `bound`, координаты зомби, дистанцию до цели, `isDead`, `isHunting`, `isUpdated`, `player.movement.nav`, наличие `stalkerBound` в `regionsWithPlayers`.

---

## 7. Пошаговый план проверки (чтобы легко дебажить)

1. **Этап 1 (Тест внутри леса с `nav == 255`):**
   Выйди далеко в лес (за пределы любого города). Введи `/stalker spawn`.
   *Проверь:*
   * Моделька зомби **появилась** перед тобой (работает `SendZombiesToPlayer`).
   * Зомби **бежит за тобой**, поворачивается и проигрывает анимацию бега (работают `FreeRoamZombieMovement`, `KeepRegionAwakePatch`, `GatherClientsPatch` и `ZombieTickPatch`).
   * Зомби **бьёт тебя с анимацией удара**, а ты можешь **убить его выстрелом** и он падает в рэгдолл.
2. **Этап 2 (Тест перехода через границы городов):**
   Убеги от зомби из леса → внутрь города №1 → выйди из города №1 → пробеги через город №0 (`stalkerBound`) → снова выйди в лес.
   *Проверь:* зомби не исчезает, не застывает статуей и не теряет агр даже после выхода из `stalkerBound` (проверка `onBoundUpdated` + повторного `SendZombiesToPlayer`).
3. **Этап 3 (Тест с 2 игроками):**
   Второй игрок стоит рядом в лесу — он тоже должен видеть зомби, его анимации и иметь возможность его застрелить.

---

## 8. Частые ошибки (памятка для локальной нейросети)

1. **Забыли скопировать `TargetTransform` при подмене `seeker`:** `FreeRoamZombieMovement.TargetTransform` будет `null` -> `NullReferenceException` на каждом тике.
2. **Телепорт `Transform.position` при включённом `CharacterController`:** в Unity изменение `transform.position` у объекта с активным `CharacterController` иногда откатывается физикой. Перед телепортом делать `cc.enabled = false; transform.position = pos; cc.enabled = true;`.
3. **Не включили `regionsWithPlayers`:** зомби на сервере бежит, но на клиенте стоит статуей, потому что `Zombie.OnUpdate()` не вызывается и `region.updates` всегда `0`.
4. **Не переотправили `SendZombiesToPlayer` после выхода игрока из `oldBound == stalkerBound`:** после посещения родного города зомби он станет невидимым для этого игрока.
5. **Вода (`EPlayerStance.SWIM`):** в `Zombie.tick()` в том же `else if` есть проверка на плавающего игрока (`player.stance.stance == EPlayerStance.SWIM`). Если игрок прыгнет в реку/море, зомби всё равно вызовет `leave(true)` — для MVP это даже логично, а при желании можно либо оставить так, либо отдельно обрабатывать остановку у берега.
6. **Очистка при выгрузке плагина (`DisposeAsync`):** обязательно снять все Harmony-патчи, остановить активных преследователей и отписаться от `Provider.onEnemyConnected`, `Provider.onEnemyDisconnected` и `player.movement.onBoundUpdated`.
