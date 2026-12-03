### DamageResourceRequestHandler

**Кратко:**  
Серверный делегат перехвата и валидации запросов на нанесение урона природным ресурсам (рубка деревьев, добыча металлической руды и валунов).

**Что хранит:**
- Сигнатуру вызова:
  `(CSteamID instigatorSteamID, Transform objectTransform, ref ushort pendingTotalDamage, ref bool shouldAllow, EDamageOrigin damageOrigin)`.

**Основные возможности:**
- Перехват урона до уменьшения здоровья дерева/ресурса: `ResourceManager.onDamageResourceRequested`.
- Запрет срубания деревьев в охраняемых зонах или спавнах: `shouldAllow = false`.
- Увеличение или уменьшение скорости добычи ресурсов: модификация `ref pendingTotalDamage`.

**Что можно читать и менять:**
- Входные данные: `instigatorSteamID`, `objectTransform`, `damageOrigin`.
- Модифицируемые аргументы: `ref pendingTotalDamage`, `ref shouldAllow`.

**Неочевидные / полезные фичи:**
- Позволяет плагинам реализовывать навыки лесоруба/шахтера с процентным бонусом к добыче или защищать декоративные деревья в городах от уничтожения игроками.

**Рекомендуемые методы:**
- Подписка: `ResourceManager.onDamageResourceRequested += OnDamageResourceRequested`.

**Ограничения:**
- Серверный валидатор добычи ресурсов.
