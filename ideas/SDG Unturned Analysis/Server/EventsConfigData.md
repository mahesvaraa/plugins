### EventsConfigData

**Кратко:**  
Серверный класс конфигурационных параметров таймеров динамических событий мира: аирдропов, погодных циклов и параметров сужения зоны в режиме Арены (`ModeConfigData.Events`).

**Что хранит:**
- Параметры аирдропов (Air Drops):
  - `Use_Airdrops: bool = true` — включение автоматического сброса контейнеров снабжения.
  - `Airdrop_Frequency_Min: float = 0.8f`, `Airdrop_Frequency_Max: float = 6.5f` — интервал между самолетами в игровых днях.
  - `Airdrop_Speed: float = 128f` — скорость полета транспортного самолета C-130 (м/с).
  - `Airdrop_Force: float = 9.5f` — подъемная сила парашюта ящика (сопротивление гравитации).
- Параметры погоды (Weather):
  - `Weather_Frequency_Multiplier: float = 1f`, `Weather_Duration_Multiplier: float = 1f`.
  - Легаси параметры дождя и снега: `Rain_Frequency_*`, `Rain_Duration_*`, `Snow_Frequency_*`, `Snow_Duration_*`.
- Параметры зоны Арены (Battle Royale Compactor):
  - `Arena_Clear_Timer: uint`, `Arena_Finale_Timer: uint`, `Arena_Restart_Timer: uint`.
  - `Arena_Min_Players: uint = 2` — минимальное число игроков для старта матча.
  - `Arena_Compactor_Damage: uint = 9` — базовый урон зоны за пределами круга.
  - `Arena_Compactor_Extra_Damage_Per_Second: float = 1f` — нарастание урона зоны каждую секунду нахождения в радиации.
  - Скорости сужения для каждого размера карт: `Arena_Compactor_Speed_Tiny..Insane`.

**Основные возможности:**
- Централизованная настройка серверной экономики аирдропов и динамики сужения арены через файл `Config.json`.

**Что можно читать и менять:**
- Поля класса `EventsConfigData`.

**Неочевидные / полезные фичи:**
- В настройке `Weather_Frequency_Multiplier` меньшее значение означает *более частую* погоду (параметр является делителем интервала).

**Рекомендуемые методы:**
- Изменять значения в `Provider.modeConfigData.Events` для кастомизации геймплея серверов.

**Ограничения:**
- Серверный класс данных.
