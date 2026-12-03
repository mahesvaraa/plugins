### ENPCConditionType

**Кратко:**  
Полный перечень типов условий проверки в квестовой системе, ветках диалогов и ассортименте торговцев NPC (`NPCCondition.type`).

**Что хранит:**
- Типы условий:
  - Прокачка и флаги: `EXPERIENCE`, `REPUTATION`, `FLAG_BOOL`, `FLAG_SHORT`, `COMPARE_FLAGS`, `SKILLSET`, `DATE_COUNTER`.
  - Квесты и вещи: `QUEST` (статус выполнения квеста), `ITEM` (наличие предметов в инвентаре), `CURRENCY` (деньги).
  - Убийства: `KILLS_ZOMBIE`, `KILLS_HORDE` (убийства маяка орды), `KILLS_ANIMAL`, `KILLS_PLAYER`, `KILLS_OBJECT`, `KILLS_TREE`.
  - Жизненные показатели: `PLAYER_LIFE_HEALTH`, `PLAYER_LIFE_FOOD`, `PLAYER_LIFE_WATER`, `PLAYER_LIFE_VIRUS`, `PLAYER_LIFE_STAMINA`.
  - Мир и окружение: `TIME_OF_DAY`, `HOLIDAY`, `WEATHER_STATUS`, `WEATHER_BLEND_ALPHA`, `IS_FULL_MOON` (полнолуние), `VOLUME_OVERLAP` (нахождение внутри триггерного объема).

**Основные возможности:**
- Серверная валидация доступности диалогов, сдачи заданий и открытия новых реплик в `DialogueAsset.GetAvailableMessage` и `QuestAsset.areConditionsMet`.

**Что можно читать и менять:**
- Значения `ENPCConditionType`.

**Неочевидные / полезные фичи:**
- Условие `VOLUME_OVERLAP` позволяет создавать позиционные квесты ("Доберись до диспетчерской вышки"), а `IS_FULL_MOON` — уникальные ночные ивенты для кровавой луны.

**Рекомендуемые методы:**
- Использовать как ключевой строительный блок сюжетных квестов и NPC.

**Ограничения:**
- Корневой enum условий NPC.
