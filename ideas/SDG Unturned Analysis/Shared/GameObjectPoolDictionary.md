### GameObjectPoolDictionary

**Кратко:**  
Централизованный словарь пулов игровых объектов, сопоставляющий префабы с их персональными экземплярами `GameObjectPool`.

**Что хранит:**
- Внутренняя коллекция:
  - `pools: Dictionary<GameObject, GameObjectPool>` — карта "Префаб -> Пул".

**Основные возможности:**
- Инстанцирование из пула с ленивой инициализацией:
  `public PoolReference Instantiate(GameObject prefab, Vector3 position, Quaternion rotation)`
  - Автоматически создает новый пул `GameObjectPool` для ранее не встречавшегося префаба.
- Предварительный прогрев пула (Pre-warming):
  `public void Instantiate(GameObject prefab, string name, int count)`
  - Создает `count` объектов в памяти заранее и сразу возвращает их в пул, исключая микрофризы в процессе игры.
- Отложенный возврат в пул по таймеру:
  `public void Destroy(GameObject element, float t)`
- Массовая очистка: `DestroyAll()` и `DestroyAllMatchingPrefab(prefab)`.

**Что можно читать и менять:**
- Методы: `Instantiate()`, `Destroy()`, `DestroyAll()`.

**Неочевидные / полезные фичи:**
- Если переданный в `Destroy` объект не содержит компонента `PoolReference` (был создан стандартным `Object.Instantiate`), метод корректно вызовет обычный `Object.Destroy`, не ломая логику.

**Рекомендуемые методы:**
- Использовать как основной фасад пулинга в плагинах и модах.

**Ограничения:**
- Класс-словарь пулов.
