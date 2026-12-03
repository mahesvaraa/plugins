### BlueprintSupply

**Кратко:**  
Модель входного ингредиента в рецепте крафта. Задает требуемый предмет, количество, правила расходования, приоритизацию качества и проверку наполненности магазинов/контейнеров.

**Что хранит:**
- Ссылку на ассет предмета: `ItemRef: CachingBcAssetRef`.
- Требуемое количество: `amount: int`.
- Флаг критичности: `isCritical: bool`.
- Флаг расходования: `ShouldConsume: bool` (`false` для многоразовых инструментов, таких как пила или сварочный аппарат).
- Правила подсчета: `CountingMethod: ECraftingInputCountingMethod`, `ShouldCountEmptyAsOne: bool`, `ShouldIncludeEmptyAmount: bool`, `ShouldExcludeFullAmount: bool`, `ShouldIncludeMaxQuality: bool`.
- Приоритет выбора: `Prioritization: ECraftingInputPrioritization` (например, первыми тратить предметы с наименьшей прочностью).

**Основные возможности:**
- Валидация соответствия предмета заданному ассету: `IsItem(ItemAsset)`.
- Поиск ассета ингредиента: `FindItemAsset()`.
- Глубокое сравнение двух условий ингредиентов: `Equals(BlueprintSupply)`.

**Что можно читать и менять:**
- Поля: `amount`, `isCritical`, `ItemRef`, `ShouldConsume`, `Prioritization`.
- Методы: `FindItemAsset()`, `IsItem(...)`.

**Неочевидные / полезные фичи:**
- `ShouldCountEmptyAsOne`: позволяет использовать пустые магазины или пустые канистры как полноценные единицы сырья в рецептах.
- `Prioritization`: позволяет рецептам автоматически забирать из инвентаря игрока сначала самые сломанные или некачественные предметы, сохраняя идеальные вещи целыми.
- `ShouldConsume = false` полностью заменило устаревший флаг `tool`.

**Рекомендуемые методы:**
- Использовать `supply.FindItemAsset()` для получения ассета предмета.

**Ограничения:**
- Поле `id` помечено как `[Obsolete]`.
