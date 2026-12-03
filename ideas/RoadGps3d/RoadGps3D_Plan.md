# Технический план реализации плагина: RoadGps3D (3D GPS-навигатор по дорогам для одного игрока)

> **Цель:** Серверный плагин для Unturned (OpenMod, `UniTask`, **без Harmony и без обязательных модов**), который строит граф всех дорог карты из `LevelRoads`, прокладывает кратчайший маршрут алгоритмом **A\*** (до метки на карте, координат или локации) и визуализирует маршрут **прямо поверх асфальта в 3D** — строго для одного конкретного игрока через `TriggerEffectParameters.SetRelevantPlayer(...)`.  
> **Проверено по исходникам:** `SmartlyDressedGames/U3-SDK` (`LevelRoads.cs`, `Road.cs`, `TriggerEffectParameters.cs`, `EffectManager.cs`, `PlayerQuests.cs`).

---

## 1. Главная архитектура: Граф дорог + A* + «Бегущая волна»

Почему нельзя просто заспавнить 300 эффектов сразу на 3 км дороги:
* Это перегрузит клиентский пул эффектов и просадит FPS игрока.
* При съезде с маршрута придётся перерисовывать всю карту.

**Правильный подход (как в *Cyberpunk 2077 / Forza / Watch Dogs*):**
1. **Один раз при загрузке карты** сервер сэмплирует все `Road` из `LevelRoads` с равномерным шагом **10 метров**, привязывает точки к реальному полотну дороги/моста через `Physics.Raycast`, сшивает перекрёстки и получает лёгкий `RoadGraph` (обычно 500–2500 узлов на всю карту).
2. Когда игрок запускает `/gps` (например, поставив обычную метку на карте `M` -> `player.quests.markerPosition`), сервер за **< 1 мс** прокладывает путь алгоритмом **A\***.
3. В реальном времени плагин рисует **«бегущее окно»** на `100–160 метров` вперёд перед игроком (адаптируясь под скорость машины!), отправляя 3D-эффекты **строго на `player.channel.owner.transportConnection`**:
   * **Режим 1 («Бегущая волна шевронов `>>>`»):** каждые `120–150 мс` спавнится эффект с коротким `Lifespan` (`1.5–2.0 сек`) в следующей точке окна `idx, idx+1, idx+2...`, повёрнутый строго по направлению к следующей точке маршрута. Выглядит как живая бегущая по дороге световая волна и **вообще не требует ручной очистки `ClearEffectByGuid`**!
   * **Режим 2 («Сплошная неоновая лента»):** если используется кастомный `EffectAsset`-полоска длиной `1 м`, сегмент между точками `A` и `B` растягивается через `parameters.scale = new Vector3(width, height, distance)` и поворачивается `SetDirection(B - A)`.
4. Если игрок свернул не туда (ушёл дальше `35 м` от ближайшей точки активного маршрута) — маршрут автоматически перестраивается за `< 1 мс`.

---

## 2. Структура проекта

```text
RoadGps3D/
├── RoadGps3D.csproj
├── openmod.plugin.yaml
├── config.yaml                           # Настройки шага, радиуса перекрёстков, эффектов, скоростей
├── RoadGps3DPlugin.cs                    # Точка входа OpenMod, запуск построения графа после Level.isLoaded
├── Models/
│   ├── RoadGpsConfig.cs                  # Конфигурация плагина
│   ├── RoadNode.cs                       # Узел графа: Id, RoadIndex, Position, GroundNormal, список рёбер
│   ├── RoadEdge.cs                       # Ребро графа: TargetNodeId, Cost (дистанция в метрах), IsIntersection
│   └── ActiveGpsSession.cs               # Активная сессия игрока: путь (List<Vector3>), индекс волны, цель
├── Graph/
│   ├── RoadGraphBuilder.cs               # Извлечение дорог из LevelRoads, равномерный сэмплинг, сшивка перекрёстков
│   ├── RoadGraph.cs                      # Хранилище узлов + быстрый поиск ближайшего узла (Spatial Grid)
│   └── AStarPathfinder.cs                # Алгоритм A* с PriorityQueue (бинарной кучей)
├── Services/
│   ├── IRoadGpsService.cs                # Публичный OpenMod-сервис навигации
│   ├── RoadGpsService.cs                 # Управление сессиями, перестроение маршрута, рендер-цикл бегущей волны
│   └── RouteEffectRenderer.cs            # Отправка 3D-эффектов (режим «Волна» и режим «Растянутая лента»)
└── Commands/
    └── GpsCommand.cs                     # /gps | /gps <location> | /gps <x> <z> | /gps stop | /gps debug
```

---

## 3. Точный API `LevelRoads` и `Road` в U3-SDK (без reflection!)

В `LevelRoads.cs` публичный метод `LevelRoads.getRoad(int index)` безопасно возвращает `null`, когда индекс доходит до конца списка дорог — **рефлексия вообще не нужна**:

```csharp
for (int roadIndex = 0; ; roadIndex++)
{
    Road road = LevelRoads.getRoad(roadIndex);
    if (road == null) break;

    if (road.joints == null || road.joints.Count < 2)
        continue;

    int segmentCount = road.isLoop ? road.joints.Count : road.joints.Count - 1;
    // Для каждого сегмента используем road.getPosition(segmentIndex, localT)
}
```

### Важнейший математический нюанс `Road.getPosition`!
В `Road.cs` метод `road.getPosition(float t)` распределяет `t` равномерно по **индексам сегментов**, а НЕ по длине в метрах (длинный прямой участок в 200 м и короткий поворот в 15 м получат одинаковый диапазон `t`).
**Как сэмплировать равномерно каждые `10 метров` (`RoadGraphBuilder.cs`):**
1. Для каждого сегмента `seg = 0 .. segmentCount - 1`:
   * Приблизительно измерить длину сегмента `segLen`, пройдя 16 подшагов `road.getPosition(seg, k / 16f)` и просуммировав `Vector3.Distance`.
   * Вычислить число шагов: `int steps = Mathf.Max(1, Mathf.RoundToInt(segLen / stepMeters))` (где `stepMeters = 10f`).
   * Взять точки `road.getPosition(seg, (float)s / steps)` для `s = 0 .. steps - 1` (и финальную точку последнего сегмента, если `!road.isLoop`).
2. **Привязка к реальной высоте асфальта и мостов:**
   ```csharp
   private Vector3 SnapToRoadSurface(Vector3 rawPos)
   {
       const int mask = RayMasks.GROUND | RayMasks.LARGE | RayMasks.MEDIUM | RayMasks.ENVIRONMENT;
       if (Physics.Raycast(rawPos + Vector3.up * 4.0f, Vector3.down, out RaycastHit hit, 10.0f, mask))
       {
           return hit.point;
       }
       rawPos.y = LevelGround.getHeight(rawPos);
       return rawPos;
   }
   ```
   Это гарантирует, что стрелки GPS не провалятся под асфальт на холмах и **лягут идеально поверх мостов**!

3. **Сшивка перекрёстков:**
   * Для каждой пары узлов `(nodeA, nodeB)` с **разных дорог** (`nodeA.RoadIndex != nodeB.RoadIndex`):
     * Если горизонтальная дистанция `<= config.IntersectionConnectRadius` (по умолчанию `16f` м)
     * И `Mathf.Abs(nodeA.Position.y - nodeB.Position.y) <= 3.0f` (защита от соединения моста с дорогой под ним!)
     * Добавить двунаправленное ребро с весом `Vector3.Distance(nodeA.Position, nodeB.Position) + 1.0f` (микро-штраф `+1м`, чтобы алгоритм не прыгал без нужды на параллельную дорогу).
   * *(Оптимизация: складывать узлы в `Dictionary<(int, int), List<RoadNode>>` — spatial grid с ячейкой `20x20` м — и проверять только 9 соседних ячеек. Построение графа даже на большой карте займёт < 15 мс!)*

---

## 4. Поиск пути (`AStarPathfinder.cs`) и финальный отрезок

### 4.1. Построение полного маршрута `BuildRoute(Vector3 startPos, Vector3 endPos)`
1. Найти ближайший `startNode` к `startPos` и ближайший `endNode` к `endPos` через `RoadGraph.FindNearestNode(...)`.
2. Если `Vector3.Distance(startPos, endPos) < 40f` (цель и так рядом) или `startNode == null` / `endNode == null` → построить прямой пунктир от `startPos` к `endPos` с шагом `10 м` (привязанный к `SnapToRoadSurface`).
3. Иначе запустить **A\*** от `startNode` до `endNode`:
   * Эвристика: `Vector3.Distance(node.Position, endNode.Position)`.
   * Использовать собственную быструю бинарную кучу (MinHeap) — никаких O(N²) сортировок списка на каждом шаге.
   * Если пути по графу нет (например, цель на отдельном острове без моста) → fallback на прямой пунктир + предупреждение игроку в чат.
4. **Сборка итогового списка точек `List<Vector3> Waypoints`:**
   * Если `startPos` далеко от `startNode` (`> 20 м`), добавить 1–N промежуточных точек въезда на дорогу.
   * Добавить все точки пути A\* по дорогам.
   * Если `endPos` далеко от `endNode` (`> 15 м`, например NPC в лесу), добавить промежуточные точки съезда с дороги до `endPos` с шагом `10 м` (привязанные к `LevelGround.getHeight`).
5. **Сглаживание дубликатов:** удалить соседние точки ближе `4 м`, чтобы эффекты не наслаивались на стыках перекрёстков.

---

## 5. Рендеринг 3D-маршрута (`RouteEffectRenderer.cs` + `RoadGpsService.cs`)

### 5.1. Отслеживание прогресса игрока по маршруту
В `ActiveGpsSession`:
* Храним `int CurrentWaypointIndex` (текущий ближайший индекс к игроку).
* На каждом тике (`150 мс`) ищем ближайшую точку в локальном окне `[Math.Max(0, CurrentWaypointIndex - 3) .. Math.Min(count - 1, CurrentWaypointIndex + 12)]`.
* **Проверка прибытия:** если `Vector3.Distance(playerPos, session.Destination) <= config.ArrivalRadius` (например, `12 м`) → выдать звук/сообщение *«Вы прибыли в точку назначения»*, очистить эффекты и завершить сессию.
* **Автоперестроение (Reroute):** если расстояние от игрока до `Waypoints[CurrentWaypointIndex]` превышает `config.OffRouteDistance` (`35 м`) и с прошлого перестроения прошло `> 2.5 сек` → пересчитать `BuildRoute(playerPos, session.Destination)`, сбросить `CurrentWaypointIndex = 0` и уведомить игрока *«Маршрут перестроен»*.

### 5.2. Режим 1: «Бегущая световая волна» (Рекомендуемый — работает и с 0 модов, и с кастомным `>` шевроном!)
* Вычисляем динамическую длину окна вперёд в зависимости от скорости игрока (если он в машине `player.movement.getVehicle()` → берём скорость транспорта `vehicle.speed`):
  ```csharp
  float speed = vehicle != null ? Mathf.Abs(vehicle.speed) : 6f;
  float lookAheadMeters = Mathf.Clamp(80f + speed * 3.0f, 80f, 180f);
  int windowPoints = Mathf.Clamp(Mathf.RoundToInt(lookAheadMeters / stepMeters), 8, 18);
  ```
* У сессии есть бегущий указатель `int WaveOffset` (`0 .. windowPoints - 1`), который на каждом тике (`120–150 мс`) сдвигается на `+1` по модулю `windowPoints`:
  ```csharp
  int idx = session.CurrentWaypointIndex + session.WaveOffset;
  if (idx < session.Waypoints.Count - 1)
  {
      Vector3 p0 = session.Waypoints[idx];
      Vector3 p1 = session.Waypoints[idx + 1];
      Vector3 dir = (p1 - p0).normalized;

      var parameters = new TriggerEffectParameters(routeEffectGuid);
      parameters.position = p0 + Vector3.up * config.HeightOffset; // +0.35f м над дорогой
      parameters.SetDirection(dir);
      parameters.scale = new Vector3(config.ScaleX, config.ScaleY, config.ScaleZ);
      parameters.reliable = false; // для частой волны лучше Unreliable (меньше нагрузка)
      parameters.SetRelevantPlayer(player);
      EffectManager.triggerEffect(parameters);
  }
  session.WaveOffset = (session.WaveOffset + 1) % windowPoints;
  ```
* **Финальный маяк над точкой назначения:** отдельно раз в `2 сек` (или один раз для долгоживущего ассета) отправлять эффект `DestinationEffectGuid` в `session.Destination + Vector3.up * 2.5f` (либо интегрироваться с `IWorldMarkerService` из первого плана!).

### 5.3. Режим 2: «Сплошная неоновая лента» (опция в `config.yaml`)
* Если используется плоский 1-метровый полосковый `EffectAsset` с `Lifespan ~1.2 сек`:
* Раз в `1.0 сек` прогоняем все сегменты `i = CurrentWaypointIndex .. CurrentWaypointIndex + windowPoints`:
  ```csharp
  Vector3 a = session.Waypoints[i];
  Vector3 b = session.Waypoints[i + 1];
  float dist = Vector3.Distance(a, b);
  if (dist < 0.5f) continue;

  var p = new TriggerEffectParameters(ribbonEffectGuid);
  p.position = (a + b) * 0.5f + Vector3.up * 0.22f;
  p.SetDirection((b - a).normalized);
  p.scale = new Vector3(0.45f, 0.05f, dist);
  p.SetRelevantPlayer(player);
  EffectManager.triggerEffect(p);
  ```

---

## 6. Удобный UX для игроков (`GpsCommand.cs`)

1. **`/gps`** (без аргументов) — **самый удобный способ!**
   * Берёт нативную метку игрока с карты (`player.quests.isMarkerPlaced` и `player.quests.markerPosition`).
   * Игрок просто открывает карту `M`, кликает куда хочет доехать, пишет `/gps` — и на дороге сразу загорается 3D-маршрут!
   * Если метка на карте не поставлена — подсказывает: *«Поставьте метку на карте (M) и введите /gps, либо используйте /gps <город>»*.
2. **`/gps <название локации>`** — ищет локацию по имени в `LevelNodes.nodes` (тип `LocationNode`, поиск без учёта регистра и по подстроке: `/gps seattle`, `/gps military`).
3. **`/gps <x> <z>`** — строит маршрут в заданные мировые координаты.
4. **`/gps stop`** — останавливает навигацию и очищает эффекты (`ClearEffectByGuid`).
5. **`/gps debug`** (только админ) — выводит статистику дорожного графа: количество дорог, узлов, найденных перекрёстков и время построения A\*.

---

## 7. Поэтапный план разработки (Milestones для локальной нейросети)

### Шаг 1 — Построение графа дорог и A* (`Graph/`)
* Реализовать `RoadNode`, `RoadEdge`, `RoadGraph`, `RoadGraphBuilder` (равномерный сэмплинг по сегментам `Road.getPosition(seg, localT)` + `SnapToRoadSurface` + сшивка перекрёстков через spatial grid) и `AStarPathfinder`.
* Добавить команду `/gps debug`, выводящую число дорог, узлов и перекрёстков, чтобы сразу убедиться, что граф на карте (например PEI / Washington / Russia) связный.

### Шаг 2 — Визуализация «Бегущей волны» и `/gps` по метке на карте
* Реализовать `ActiveGpsSession`, `RouteEffectRenderer`, `RoadGpsService` и `GpsCommand` (`/gps`, `/gps <location>`, `/gps stop`).
* Подписаться на `Provider.onEnemyDisconnected` (очистка сессии при выходе игрока) и `PlayerLife.onPlayerDied` (опционально останавливать или продолжать GPS).
* **Тест с 2 игроками:** игрок А ставит метку на карте и едет по маршруту — он видит бегущие по дороге эффекты; пассажир/игрок Б рядом эффектов не видит.

### Шаг 3 — Автоперестроение, адаптация под скорость авто и Режим 2 (лента)
* Добавить проверку съезда с маршрута (`OffRouteDistance` → автоперестроение A\*).
* Добавить адаптивную длину окна по `vehicle.speed` и опцию `RenderMode: Wave | Ribbon` в `config.yaml`.
* Опционально: добавить интеграцию с `PersonalWorldMarkers` (чтобы над конечной точкой маршрута автоматически появлялась 3D-стрелка `V`!).

---

## 8. Чек-лист подводных камней (приложить к промпту для LLM)

1. **Инициализация графа только после загрузки уровня:** если `Level.isLoaded == false` на момент `OnLoadAsync()`, подписаться на `Level.onLevelLoaded` (или дождаться `await UniTask.WaitUntil(() => Level.isLoaded)` в main thread), иначе `LevelRoads.getRoad(0)` вернёт `null`!
2. **Не использовать равномерный шаг по `road.getPosition(float t)`:** `t` в `Road.cs` не пропорционален длине в метрах — обязательно сэмплировать по сегментам `road.getPosition(int segmentIndex, float localT)` с оценкой длины каждого сегмента.
3. **Защита от мостов при сшивке перекрёстков:** обязательно проверять `Mathf.Abs(nodeA.Position.y - nodeB.Position.y) <= 3.0f`, иначе GPS предложит «спрыгнуть с моста на дорогу под ним».
4. **Тихий эффект без громкого звука:** при тестировании на 0 модах выбирать ванильный `EffectAsset` без громкого звука взрыва/выстрела (иначе каждые 150 мс в ушах игрока будет канонада!). В идеале сделать в Unity один лёгкий `EffectAsset` (3D-стрелка `>` или светящаяся полоска без AudioSource, `Lifespan 1.8`).
5. **Все вызовы `Physics.Raycast`, `LevelRoads`, `EffectManager.triggerEffect` выполнять строго в главном потоке Unity (`await UniTask.SwitchToMainThread()`).**
6. **Очистка ресурсов в `DisposeAsync`:** отменить `CancellationTokenSource`, остановить все активные сессии и очистить `RouteEffectGuid` у всех онлайн-игроков.
