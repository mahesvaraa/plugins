### CraftingTagPhysicsUtil

**Кратко:**  
Высокопроизводительный статический класс пространственного физического поиска провайдеров тегов крафта (верстаков, наковален, костров, печей) вокруг персонажа без выделения памяти (NonAlloc).

**Что хранит:**
- Статические буферы коллайдеров и провайдеров: `colliders: Collider[256]`, `tagProviders: HashSet<ICraftingTagProvider>`, `pendingTags: HashSet<TagAsset>`.

**Основные возможности:**
- Поиск всех провайдеров тегов в радиусе сферы: `QueryTagProviders(Vector3 position, float radius, HashSet<ICraftingTagProvider> results)`.
  - Сбор коллайдеров через `Physics.OverlapSphereNonAlloc`.
  - Поиск интерфейса `ICraftingTagProvider` в родительской иерархии.
  - Проверка прямой видимости без сплошных препятствий через `Physics.Linecast` (исключает крафт сквозь стены базы).
- Сбор всех доступных тегов в точке: `QueryAvailableTags(Vector3 position, float radius, HashSet<TagAsset> results)`.
- Быстрая проверка доступности конкретного тега крафта: `IsTagAvailableAtPosition(Vector3 position, float radius, TagAsset tag): bool`.

**Что можно читать и менять:**
- Статические методы: `QueryTagProviders`, `QueryAvailableTags`, `IsTagAvailableAtPosition`.

**Неочевидные / полезные фичи:**
- Проверка луча `Physics.Linecast` маскирует слой самого целевого объекта, исключая ложные самопересечения коллайдеров станка.
- Автоматически расширяет размер буфера аллокацией, если количество найденных коллайдеров превысило начальные 256 штук.

**Рекомендуемые методы:**
- Использовать на сервере при валидации возможности крафта предмета игроком (`PlayerCrafting.craft`).

**Ограничения:**
- Вызовы только из главного потока Unity.
