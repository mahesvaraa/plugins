### DamageToolPlayerDamagedHandler

**Кратко:**  
Устаревший серверный делегат перехвата события нанесения урона игроку (`DamageTool.playerDamaged`).

**Что хранит:**
- Сигнатуру вызова:
  `(Player player, ref EDeathCause cause, ref ELimb limb, ref CSteamID killer, ref Vector3 direction, ref float damage, ref float times, ref bool canDamage)`.

**Основные возможности:**
- Перехват урона игроку до его применения к здоровью.
- Блокировка получения урона: `canDamage = false` (режим бога, спавн-протекшн, защита в лобби).
- Подмена причины смерти, виновника (`killer`) или пораженной конечности (`limb`).
- Модификация числового урона: `ref damage`, `ref times`.

**Что можно читать и менять:**
- Входной параметр: `player`.
- Модифицируемые аргументы: `ref cause`, `ref limb`, `ref killer`, `ref direction`, `ref damage`, `ref times`, `ref canDamage`.

**Неочевидные / полезные фичи:**
- Дает полный контроль над входящим уроном игрока, позволяя переопределять убийцу (например, засчитывать фраг владельцу установленной ловушки или мины).

**Рекомендуемые методы:**
- Рекомендуется заменять на актуальное событие `DamageTool.damagePlayerRequested`.

**Ограничения:**
- Помечен атрибутом `[Obsolete]`.
