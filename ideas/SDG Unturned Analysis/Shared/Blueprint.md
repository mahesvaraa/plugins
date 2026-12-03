### Blueprint

**Кратко:**  
Основная модель чертежа/рецепта крафта в Unturned. Определяет входные ингредиенты (`supplies`), целевой предмет (`TargetItem`), результат (`outputs`), требования к навыкам персонажа, условия квестов и необходимые теги окружения (костры, верстаки, наковальни).

**Что хранит:**
- Индекс чертежа у владельца (`Index: byte`) и строковое имя (`Name: string`).
- Тип операции (`Operation: EBlueprintOperation` — стандартный крафт, зарядка патронов `FillTargetItem`, ремонт `RepairTargetItem`).
- Входные ресурсы (`supplies: BlueprintSupply[]`) и целевой предмет (`TargetItem: BlueprintSupply`).
- Выходные предметы (`outputs: BlueprintOutput[]`).
- Требования к навыкам: `SkillSpecialityIndex`, `SkillIndex`, требуемый уровень (`level: byte`).
- Требуемые теги окружения: `RequiresNearbyCraftingTags: CachingAssetRef[]` (например, тепло от костра или зона верстака).
- Статические требования карты/режима: `RequiresStaticTags: CachingAssetRef[]`.
- Условия NPC-квестов (`questConditions: INPCCondition[]`) и дополнительные награды (`questRewards: INPCReward[]`).
- Флаг переноса состояния предмета (`transferState: bool`) и флаг сброса модулей/обвесов (`withoutAttachments: bool`).
- Эффект крафта/строительства (`BuildEffectGuid: Guid`).

**Основные возможности:**
- Определение правил преобразования одних предметов в другие.
- Поддержка рецептов починки (`RepairTargetItem`) и зарядки магазинов патронами (`FillTargetItem`).
- Проверка необходимости наличия навыка для крафта: свойство `RequiresSkill`.
- Перенос качества и состояния с исходного предмета на результат крафта (`transferState`).

**Что можно читать и менять:**
- Свойства: `Index`, `Name`, `Owner`, `Operation`, `supplies`, `TargetItem`, `outputs`, `RequiresNearbyCraftingTags`, `level`, `transferState`, `questConditions`.
- Получение ассета владельца: `GetOwnerAsset()`.

**Неочевидные / полезные фичи:**
- В отличие от старой системы, инструменты больше не задаются отдельным полем `tool` — теперь это обычный элемент в `supplies` с флагом `ShouldConsume = false`.
- Свойство `withoutAttachments`: если включено вместе с `transferState`, при перекрафте оружия все обвесы удаляются, а качество и прочность сохраняются.
- `canBeVisibleWhenSearchedWithoutRequiredItems = false` позволяет скрывать секретные или внутренние чертежи из общего поиска рецептов в меню.

**Рекомендуемые методы:**
- Использовать `Operation` вместо устаревшего enum `type`.
- Проверять возможность крафта через класс `BlueprintStatus`.

**Ограничения:**
- Поля `tool`, `toolCritical`, `id`, `type`, `skill` помечены как `[Obsolete]`.
