### EffectAsset

**Кратко:**  
Базовый конфигурационный ассет визуальных эффектов, звуков, взрывов, брызг крови и сотрясений экрана (`EAssetType.EFFECT`).

**Что хранит:**
- Графические префабы и звуки:
  - `effect: GameObject` — визуальный префаб партиклов и меша.
  - `OneShotAudio: AudioReference` — аудиоклип выстрела/взрыва/звука.
  - `splatters: GameObject[]` — префабы брызг крови/слизи на поверхностях.
- Физические и временные параметры:
  - `lifetime: float`, `lifetimeSpread: float` — время жизни эффекта до авто-удаления.
  - `gore: bool` — флаг расчлененки/крови (отключается цензурой в настройках).
  - `splatter: byte`, `splatterLifetime: float`, `splatterLifetimeSpread: float`.
  - `splatterLiquid: bool`, `splatterTemperature: EPlayerTemperature`.
  - `isStatic: bool`, `isMusic: bool`, `randomizeRotation: bool`.
- Мультиплеер и серверная репликация:
  - `relevantDistance: float` — радиус сетевой репликации: в мультиплеере эффект рассылается только игрокам в пределах этой дистанции (снижает сетевой трафик).
  - `spawnOnDedicatedServer: bool` — требуется ли спавнить префаб на выделенном сервере (по умолчанию false, эффекты рендерятся на клиентах).
  - `blastmarkEffectGuid: Guid` — GUID эффекта выжженной земли/воронки после взрыва (`blast`).
  - `cameraShakeRadius: float`, `cameraShakeMagnitudeDegrees: float` — параметры сотрясения камеры окружающих игроков.

**Основные возможности:**
- Загрузка из Unity-бандлов и `.dat` конфигураций: метод `PopulateAsset`.
- Поиск дочернего эффекта следа воронки: `FindBlastmarkEffectAsset()`.
- Спавн на сервере и клиентах через фасад `EffectManager.triggerEffect`.

**Что можно читать и менять:**
- Свойства: `effect`, `OneShotAudio`, `splatters`, `gore`, `lifetime`, `relevantDistance`, `spawnOnDedicatedServer`, `cameraShakeRadius`, `cameraShakeMagnitudeDegrees`.
- Метод: `FindBlastmarkEffectAsset()`.

**Неочевидные / полезные фичи:**
- Параметр `relevantDistance` критичен для производительности сервера: если эффект взрыва гранаты имеет радиус 128м, сервер не будет тратить сетевые пакеты на клиентов на противоположном конце карты.
- Поддерживает только аудио-эффекты (`OneShotAudio` без префаба `effect = null`), оптимизируя воспроизведение фоновых звуков.

**Рекомендуемые методы:**
- Использовать для создания эффектов оружия, попаданий, взрывов и окружения.

**Ограничения:**
- Экземпляр ассета `Asset`.
