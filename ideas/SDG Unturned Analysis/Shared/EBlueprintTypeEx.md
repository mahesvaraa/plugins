### EBlueprintTypeEx

**Кратко:**  
Статический класс методов расширения для трансляции устаревшего перечисления `EBlueprintType` в современные ассеты категориальных тегов (`TagAsset`).

**Что хранит:**
- Массив закэшированных ссылок на теги категорий: `legacyBlueprintTypeCategoryTagRefs: CachingAssetRef[10]`.
- Ссылку на категориальный тег утилизации предметов: `salvageCategoryTagRef: CachingAssetRef`.

**Основные возможности:**
- Получение закэшированной ссылки на ассет тега по enum: `GetCategoryTagRef(this EBlueprintType type): CachingAssetRef`.
- Разрешение ссылки и получение инстанса тега: `GetCategoryTag(this EBlueprintType type): TagAsset`.

**Что можно читать и менять:**
- Статические поля: `legacyBlueprintTypeCategoryTagRefs`, `salvageCategoryTagRef`.
- Методы расширения: `GetCategoryTagRef`, `GetCategoryTag`.

**Неочевидные / полезные фичи:**
- Обеспечивает 100% обратную совместимость со старыми модами: если в `.dat` файле предмета указан старый `Type Tool` или `Type Barricade`, игра прозрачно сопоставляет его с соответствующим GUID нового тега категории.

**Рекомендуемые методы:**
- Использовать при миграции и парсинге старых файлов чертежей.

**Ограничения:**
- Статический класс расширений.
