### InteractableLibrary

**Кратко:**  
Ключевой серверный компонент библиотеки и банка опыта (XP Bank), позволяющий игрокам безопасно хранить очки опыта на базе, снимать их или вносить депозит с удержанием налога (комиссии).

**Что хранит:**
- Владельцы и безопасность:
  - `_owner: CSteamID`, `_group: CSteamID` — владельцы библиотеки.
  - `isLocked: bool` — заперта ли библиотека для посторонних.
- Параметры банка (из `ItemLibraryAsset`):
  - `_capacity: uint` — максимальная вместимость опыта (например, 10 000 XP).
  - `_tax: byte` — процент комиссии/налога при депозите (0..100%).
  - `_amount: uint` — текущий баланс хранящегося опыта.
- Сетевые RPC:
  - `SendAmount: ClientInstanceMethod<uint>`, `SendTransferLibraryRequest: ServerInstanceMethod<byte, uint>`.

**Основные возможности:**
- Валидация доступа (`checkTransfer`):
  - Если заперто (`isLocked`), доступ открыт только владельцу или соклановцам.
- Открытие интерфейса:
  - `use()` — открывает UI хранилища опыта `PlayerBarricadeLibraryUI.open(this)`.
- Серверный RPC транзакций `ReceiveTransferLibraryRequest(context, transaction, delta)`:
  - Проверка дистанции (до 20м), жизни игрока и прав доступа.
  - Депозит опыта (`transaction == 0`):
    - Рассчитывает налог: `num = Ceil(delta * (tax / 100))`.
    - Проверяет баланс игрока `delta <= player.skills.experience` и лимит банка `netDelta + amount <= capacity`.
    - Списывает опыт у игрока `player.skills.askSpend(delta)`.
    - Пополняет счет банка на `delta - tax`.
  - Снятие опыта (`transaction == 1`):
    - Проверяет доступность средств в банке `delta <= amount`.
    - Списывает опыт из банка и начисляет персонажу `player.skills.askAward(delta)`.
  - Синхронизация:
    - Надежный RPC `SendAmount.InvokeAndLoopback` обновляет UI клиентам в регионе.
    - Мгновенная запись нового баланса в байты сохранения `barricade.state` со смещением 16 (`BitConverter.GetBytes(num3)`).

**Что можно читать и менять:**
- Свойства: `owner`, `group`, `amount`, `capacity`, `tax`.
- Методы: `updateAmount(newAmount)`, `ClientTransfer(transaction, delta)`.

**Неочевидные / полезные фичи:**
- Комиссия за депозит рассчитывается с округлением вверх `Math.Ceiling`, предотвращая эксплойты с дробными частями опыта при мелких частых транзакциях.

**Рекомендуемые методы:**
- Использовать для исследования клановых банков опыта и экономических механик.

**Ограничения:**
- Серверный финансовый компонент хранения опыта.
