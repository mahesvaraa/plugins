### BarricadeDrop

**Кратко:**  
Представление активной баррикады в сцене игрового мира. Связывает физическую 3D-модель Unity, интерактивную логику `Interactable`, серверные метаданные `BarricadeData` и уникальный сетевой сетевой идентификатор `NetId`.

**Что хранит:**
- 3D-модель постройки (`model`: `Transform`).
- Интерактивный компонент (`interactable`: `Interactable` — сейф, дверь, кровать, турель и др.).
- Сетевой идентификатор экземпляра (`_netId`: `NetId`).
- Ссылку на серверные метаданные (`serversideData`: `BarricadeData`).
- Ассет баррикады (`asset`: `ItemBarricadeAsset`).
- Статические ссылки на сетевые методы RPC:
  - `SendHealth` (клиентский)
  - `SendTransform` (клиентский)
  - `SendTransformRequest` (серверный)
  - `SendOwnerAndGroup` (клиентский)
  - `SendUpdateState` (клиентский)
  - `SendSalvageRequest` (серверный)
- Глобальное событие запроса разборки: `OnSalvageRequested_Global`.

**Основные возможности:**
- Синхронизация здоровья по сети: `ReceiveHealth(byte hp)` обновляет компонент `Interactable2HP`.
- Перемещение и вращение в мире: `ReceiveTransform` и серверный RPC запрос на перемещение `ReceiveTransformRequest` (с проверкой прав плагинов через `BarricadeManager.onTransformRequested`).
- Разборка (Salvage) баррикады: серверный RPC `ReceiveSalvageRequest` с валидацией таймера, здоровья, прав владельца и перехватом через событие `OnSalvageRequested_Global`.
- Смена владельца и группы: `ReceiveOwnerAndGroup(ulong newOwner, ulong newGroup)`.
- Динамическое обновление бинарного состояния интерактива: `ReceiveUpdateState(byte[] newState)`.
- Корректная регистрация и освобождение сетевых идентификаторов в `NetIdRegistry` (`AssignNetId`, `ReleaseNetId`).

**Что можно читать и менять:**
- Свойства: `model`, `interactable`, `instanceID`, `asset`, `IsChildOfVehicle`.
- Серверные данные: `GetServersideData()`.
- Сетевой ID: `GetNetId()`.
- Событие: подписка на `BarricadeDrop.OnSalvageRequested_Global`.

**Неочевидные / полезные фичи:**
- `IsChildOfVehicle` позволяет мгновенно определить, установлена ли баррикада на автомобиле/катере/вертолете.
- При перемещении баррикады (`ReceiveTransform`) метод автоматически пересчитывает координаты региона карты `BarricadeRegion` и при пересечении границы чанков переносит объект в новый чанк как в памяти сервера, так и у клиентов.
- Поддерживает перехват разборки построек через событие `OnSalvageRequested_Global(barricade, client, ref shouldAllow)`.

**Рекомендуемые методы:**
- Для получения серверных данных использовать `GetServersideData()`.
- Для подписки на попытки сноса базы: `OnSalvageRequested_Global += Handler`.

**Ограничения:**
- Полноценные данные `serversideData` доступны только на сервере. На клиенте хранятся в основном визуальные и интерактивные компоненты.
