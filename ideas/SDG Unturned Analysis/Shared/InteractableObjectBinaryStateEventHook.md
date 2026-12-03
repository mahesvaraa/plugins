### InteractableObjectBinaryStateEventHook

**Кратко:**  
Компонент Unity MonoBehaviour (`[AddComponentMenu("Unturned/IOBS Event Hook")]`), привязывающий события UnityEvent (`OnStateEnabled`, `OnStateDisabled`) к двухпозиционным интерактивным объектам карты `InteractableObjectBinaryState`.

**Что хранит:**
- События Unity:
  - `OnStateEnabled: UnityEvent` — срабатывает при переходе объекта во включенное/открытое состояние.
  - `OnStateDisabled: UnityEvent` — срабатывает при переходе в выключенное состояние.
- Настройки выполнения:
  - `InvokeWhenInitialized: bool = true` — вызывать ли события сразу при загрузке карты.
  - `InvokeEventsAuthorityOnly: bool` — вызывать ли события исключительно на сервере/в одиночной игре.
  - `ChangeStateAuthorityOnly: bool` — разрешать ли переключение только серверу.
  - `ListenServerHostMode: EListenServerHostMode` — режим работы в одиночной игре (RequestAsClient или OverrideState).

**Основные возможности:**
- Управление состоянием объекта через методы Unity:
  - `GotoEnabledState()` — включить объект.
  - `GotoDisabledState()` — выключить объект.
  - `ToggleState()` — инвертировать текущее состояние.
- Автоматическая привязка к родительскому `InteractableObjectBinaryState` в методе `Start()`.

**Что можно читать и менять:**
- Поля инспектора: события `OnStateEnabled`, `OnStateDisabled`, флаги авторизации.
- Публичные методы изменения состояния для триггеров Unity.

**Неочевидные / полезные фичи:**
- В связке с флагом ассета `Interactability_Remote` позволяет разработчикам карт создавать интерактивные сцены и головоломки без программирования на C#, управляя освещением, звуками и анимациями прямо через инспектор Unity.

**Рекомендуемые методы:**
- Использовать на префабах кастомных объектов карт для триггеров и катсцен.

**Ограничения:**
- Компонент Unity монтируется на префабы уровня.
