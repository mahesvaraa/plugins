### AirdropInfo

**Кратко:**  
Класс динамического состояния активного самолёта аирдропа в мире. Хранит координаты, скорость, тайминги сброса и ссылку на спавн-таблицу груза на сервере.

**Что хранит:**
- Трансформ самолёта (`model`: `Transform`).
- Текущие координаты самолёта в пространстве (`state`: `Vector3`).
- Вектор скорости движения самолёта (`Velocity`: `Vector3`).
- Ссылку на таблицу лута для сброса (`ServerCargoSpawnTableRef`: `CachingAssetRef`).
- Координаты точки сброса посылки (`ServerDropPosition`: `Vector3`).
- Оставшееся серверное время до сброса груза (`ServerTimeUntilDrop`: `float`).
- Флаг, был ли груз уже сброшен (`ServerHasDeployedCarepackage`: `bool`).
- Постоянную силу/ускорение сброса (`ServerConstantForce`: `float`).

**Основные возможности:**
- Отслеживание физического полета самолёта и времени до сброса груза.
- Управление состоянием сброса контейнера на сервере.

**Что можно читать и менять:**
- Можно читать и менять позицию (`state`), вектор скорости (`Velocity`), таймер (`ServerTimeUntilDrop`), позицию сброса (`ServerDropPosition`), флаг сброса (`ServerHasDeployedCarepackage`) и таблицу спавна (`ServerCargoSpawnTableRef`).

**Неочевидные / полезные фичи:**
- Большинство ключевых параметров (`ServerCargoSpawnTableRef`, `ServerDropPosition`, `ServerTimeUntilDrop`, `ServerHasDeployedCarepackage`, `ServerConstantForce`) обрабатываются исключительно на сервере. Клиент получает только визуальную позицию и скорость.

**Рекомендуемые методы:**
- Использовать свойства `Velocity`, `ServerCargoSpawnTableRef`, `ServerDropPosition`, `ServerTimeUntilDrop`, `ServerHasDeployedCarepackage`.
- Устаревшие поля `id`, `direction`, `speed`, `delay`, `force`, `dropped`, `dropPosition` помечены как `[Obsolete]` и заменены серверными свойствами.

**Ограничения:**
- Попытка читать серверные свойства на клиенте вернет дефолтные или некорректные значения, так как логика сброса изолирована на сервере.
