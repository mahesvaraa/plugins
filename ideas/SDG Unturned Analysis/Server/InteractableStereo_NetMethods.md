### InteractableStereo_NetMethods

**Кратко:**  
Автоматически сгенерированный статический класс NetPak кодогенерации RPC-вызовов для стереосистем и бумбоксов `InteractableStereo`.

**Что хранит:**
- Методы сериализации:
  - `ReceiveTrack_Read` / `ReceiveTrack_Write` — передача GUID выбранного трека `Guid newTrack` с отложенным вызовом `ReceiveTrack_DeferredRead`.
  - `ReceiveTrackRequest_Read` / `ReceiveTrackRequest_Write` — серверный прием запроса смены трека.
  - `ReceiveChangeVolume_Read` / `ReceiveChangeVolume_Write` — передача громкости `byte newVolume` (0..100).
  - `ReceiveChangeVolumeRequest_Read` / `ReceiveChangeVolumeRequest_Write` — серверный прием запроса громкости.

**Основные возможности:**
- Сериализация GUID и 8-битного сжатого значения громкости через NetPak.
- Адресация к объекту по `NetId`.

**Что можно читать и менять:**
- Внутренние методы NetPak.

**Неочевидные / полезные фичи:**
- Использование GUID позволяет модовым трекам корректно воспроизводиться на любых серверах независимо от порядка загрузки мастер-бандлов.

**Рекомендуемые методы:**
- Использовать для анализа сетевых протоколов аудиосистемы.

**Ограничения:**
- Сгенерированный служебный класс.
