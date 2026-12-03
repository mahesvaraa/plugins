### CommandUnlockNpcAchievement

**Кратко:**  
Серверная чит-команда принудительного открытия достижения Steam игроку (`UnlockNpcAchievement <id>`).

**Что хранит:**
- Внутреннее имя команды `"UnlockNpcAchievement"`.

**Основные возможности:**
- Проверка активности читов: `Provider.hasCheats`.
- Отправка сетевого RPC на клиент игрока: `player.sendAchievementUnlocked(parameter)`.

**Что можно читать и менять:**
- Конструктор `CommandUnlockNpcAchievement(Local newLocalization)`.

**Неочевидные / полезные фичи:**
- Вызывает на клиенте стандартную процедуру Steamworks API `SteamUserStats.SetAchievement`, разблокируя достижение в профиле игрока без прохождения всей сюжетной цепочки.

**Рекомендуемые методы:**
- Использовать для отладки триггеров наград и достижений на кастомных сюжетных картах.

**Ограничения:**
- Требует включенных читов (`Provider.hasCheats`).
