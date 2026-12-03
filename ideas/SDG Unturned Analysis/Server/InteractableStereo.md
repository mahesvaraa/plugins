### InteractableStereo

**Кратко:**  
Серверный и клиентский компонент музыкального центра и бумбокса (Stereo / Boombox), управляющий выбором саундтрека по GUID, цикличным воспроизведением музыки в 3D-пространстве и регулировкой громкости.

**Что хранит:**
- Параметры звука:
  - `track: AssetReference<StereoSongAsset>` — ссылка на ассет трека по GUID.
  - `_volume: float` — громкость воспроизведения (0.0 .. 1.0).
  - `audioSource: AudioSource` — компонент пространственного звука Unity.
- Сетевые RPC:
  - `SendTrack: ClientInstanceMethod<Guid>`, `SendTrackRequest: ServerInstanceMethod<Guid>`.
  - `SendChangeVolume: ClientInstanceMethod<byte>`, `SendChangeVolumeRequest: ServerInstanceMethod<byte>`.

**Основные возможности:**
- Управление треками (`updateTrack`):
  - Поиск музыкального ассета `StereoSongAsset` по GUID.
  - Загрузка аудиоклипа из ресурсов MasterBundle (`songMbRef`) или Content (`songContentRef`).
  - Установка флага зацикливания `audioSource.loop = stereoSongAsset.isLoop` и запуск воспроизведения.
- Управление громкостью:
  - `compressedVolume: byte` — сжатие значения громкости в 1 байт (0..100) для сетевой экономии.
- Взаимодействие игрока:
  - `use()` — открытие интерфейса выбора пластинки и громкости `PlayerUI.instance.boomboxUI.open(this)`.
- Серверные RPC:
  - `ReceiveTrackRequest` — смена трека и репликация `ReceiveTrack`.
  - `ReceiveChangeVolumeRequest` — смена громкости и репликация `ReceiveChangeVolume`.

**Что можно читать и менять:**
- Свойства: `volume`, `compressedVolume`, `track`.
- Методы: `updateTrack(Guid)`, `ClientSetTrack(Guid)`, `ClientChangeVolume(byte)`.

**Неочевидные / полезные фичи:**
- GUID пластинки сохраняется прямо в бинарном состоянии баррикады `state` (первые 16 байт) со значением громкости на 17-м байте, что сохраняет играющую песню даже после перезагрузки сервера.

**Рекомендуемые методы:**
- Использовать на префабах радиоприемников, граммофонов и переносных магнитофонов.

**Ограничения:**
- Интерактивный компонент пространственного аудио.
