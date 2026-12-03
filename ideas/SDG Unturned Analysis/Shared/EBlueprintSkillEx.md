### EBlueprintSkillEx

**Кратко:**  
Статический класс методов расширения для перечисления `EBlueprintSkill`.

**Что хранит:**
- Методы расширения без состояния.

**Основные возможности:**
- Форматирование в PascalCase строку: `ToStringPascalCase(this EBlueprintSkill skill)`.
- Преобразование навыка в точные индексы специализации и дерева навыков персонажа:
  `ToSkillIndices(this EBlueprintSkill skill, out int specialityIndex, out int skillIndex)`:
  - `CRAFT` -> ветка `specialityIndex = 2` (Support), индекс навыка `skillIndex = 1`.
  - `COOK` -> ветка `specialityIndex = 2` (Support), индекс навыка `skillIndex = 3`.
  - `REPAIR` -> ветка `specialityIndex = 2` (Support), индекс навыка `skillIndex = 7`.
  - Все остальные -> `-1, -1`.

**Что можно читать и менять:**
- Статические методы расширения: `ToStringPascalCase`, `ToSkillIndices`.

**Неочевидные / полезные фичи:**
- Обеспечивает прямую трансляцию enum рецепта в массив прокачки навыков игрока `PlayerSkills.skills[specialityIndex][skillIndex]`, исключая дублирование логики и хардкод индексов.

**Рекомендуемые методы:**
- Использовать для проверки уровня навыка игрока перед созданием предмета.

**Ограничения:**
- Статический класс расширений.
