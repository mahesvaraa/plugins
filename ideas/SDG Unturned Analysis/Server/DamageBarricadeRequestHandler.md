### DamageBarricadeRequestHandler

**Кратко:**  
Серверный делегат перехвата и валидации запросов на нанесение урона баррикадам, турелям, дверям и генераторам (`BarricadeManager.onDamageBarricadeRequested`).

**Что хранит:**
- Сигнатуру вызова:
  `(CSteamID instigatorSteamID, Transform barricadeTransform, ref ushort pendingTotalDamage, ref bool shouldAllow, EDamageOrigin damageOrigin)`.

**Основные возможности:**
- Перехват урона до его применения к данным баррикады.
- Полная отмена урона: установка `shouldAllow = false` (например, защита баз в безопасных зонах, запрет рейда в ночное время, защита новичков).
- Модификация входящего урона: изменение `ref pendingTotalDamage` (усиление урона от C4, ослабление пуль).
- Анализ источника: параметр `damageOrigin` (`Mega_Zombie`, `Bullet_Explosion`, `Vehicle`, `Charge`).

**Что можно читать и менять:**
- Входные данные: `instigatorSteamID`, `barricadeTransform`, `damageOrigin`.
- Модифицируемые аргументы: `ref pendingTotalDamage`, `ref shouldAllow`.

**Неочевидные / полезные фичи:**
- Позволяет плагинам полностью контролировать механику рейдов на сервере без перезаписи сетевых RPC-методов.
- `instigatorSteamID` может быть равен `CSteamID.Nil`, если урон нанесен окружением или зомби.

**Рекомендуемые методы:**
- Подписка: `BarricadeManager.onDamageBarricadeRequested += OnDamageBarricadeRequested`.

**Ограничения:**
- Вызывается строго на стороне сервера.
