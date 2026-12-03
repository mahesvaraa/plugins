### BlueprintStatus

**Кратко:**  
Центральный класс проверки возможности крафта рецепта конкретным игроком. Анализирует наличие необходимых ресурсов, навыков, источников тепла/верстаков и условий NPC, рассчитывает рейтинг готовности к крафту и максимальное число повторений.

**Что хранит:**
- Ссылку на чертеж: `blueprint: Blueprint`.
- Статусы входных ингредиентов: `inputItems: List<BlueprintInputItemStatus>`.
- Статус целевого предмета: `targetStatus: BlueprintInputItemStatus`.
- Флаги нехватки: `isMissingRequiredSkill`, `isMissingAnyNpcConditions`, `isMissingTargetItem`, `isMissingAnyCriticalInputItem`.
- Количество недостающих тегов крафта: `missingCraftingTagsCount: int`.
- Суммарное число недостающих предметов: `totalMissingInputItemsCount: int`.
- Нормализованный рейтинг доступности крафта от 0.0 до 1.0: `normalizedCraftability: float`.
- Пул переиспользуемых структур статусов: `inputItemsPool`.

**Основные возможности:**
- Итоговая проверка возможности скрафтить предмет: свойство `IsCraftable: bool`.
- Расчет максимального количества предметов, которое игрок может изготовить из имеющихся ресурсов прямо сейчас: `EstimateMaxCraftingRepeatCount()`.
- Расчет общего количества продукции для планировщика строительства баз (Housing Planner): `EstimateOutputMaxAmount(int outputIndex)`.
- Расчет скоринга пригодности (`UpdateCraftabilityScore`) для сортировки списка рецептов в интерфейсе от самых доступных к недоступным.
- Предварительный расчет качества и состояния (`GetPreviewOutputTransferState`), переносимого на создаваемый предмет.

**Что можно читать и менять:**
- Свойство готовности: `IsCraftable`.
- Методы оценки объемов: `EstimateMaxCraftingRepeatCount()`, `EstimateOutputMaxAmount(...)`.
- Рейтинг: `normalizedCraftability`.

**Неочевидные / полезные фичи:**
- `EstimateMaxCraftingRepeatCount` учитывает, какие именно предметы расходуются (`blueprintSupply.ShouldConsume`), поэтому инструменты (например, пила или молоток) не ограничивают крафт делением количества.
- Имеет внутренний пул объектов (`inputItemsPool`), что исключает создание мусора (GC Alloc) при ежекадровом пересчете сотен рецептов в меню инвентаря.

**Рекомендуемые методы:**
- Использовать `IsCraftable` для валидации запросов на крафт на сервере и клиенте.
- Использовать `EstimateMaxCraftingRepeatCount()` для кнопок "Скрафтить всё".

**Ограничения:**
- Внутренний оптимизированный класс подсистемы крафта (`internal`).
