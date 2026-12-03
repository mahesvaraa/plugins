### InteractableObjectDialogue

**Кратко:**  
Серверный и клиентский компонент неодушевленных диалоговых объектов карты (терминалы компьютеров, радиоприемники, доски объявлений, таксофоны), реализующий интерфейс собеседника `IDialogueTarget`.

**Что хранит:**
- Наследует `InteractableObject` и реализует `IDialogueTarget`.
- Ссылается на диалог через `base.objectAsset.FindInteractabilityDialogueAsset()`.

**Основные возможности:**
- Реализация контракта `IDialogueTarget`:
  - `GetDialogueTargetWorldPosition()` — мировая позиция объекта.
  - `GetDialogueTargetNetId()` — сетевой ID через `NetIdRegistry.GetTransformNetId`.
  - `ShouldServerApproveDialogueRequest(withPlayer)` — серверная проверка выполнения предварительных квестовых условий `areConditionsMet(withPlayer)`.
  - `FindStartingDialogueAsset()` — поиск начальной реплики в ассете объекта.
  - `GetDialogueTargetNameShownToPlayer()` — имя в заголовке диалогового окна.
- Взаимодействие игрока (`use`):
  - Отправляет серверный RPC-запрос на начало разговора `ObjectManager.SendTalkWithNpcRequest.Invoke(NetId)`.
- Подсказки интерфейса:
  - `checkHint`: если есть невыполненные условия `interactabilityConditionsList`, выводит красный текст требования квеста (`EPlayerMessage.CONDITION`); при успехе выводит `EPlayerMessage.INTERACT`.

**Что можно читать и менять:**
- Методы проверки условий и поиска диалогов.

**Неочевидные / полезные фичи:**
- Позволяет игрокам вести полноценные диалоги с сюжетными компьютерами и терминалами точно так же, как с живыми NPC, включая проверку квестов и выдачу наград.

**Рекомендуемые методы:**
- Использовать для сюжетных квестовых терминалов, радиовышек и записок на картах.

**Ограничения:**
- Диалоговый объект окружения.
