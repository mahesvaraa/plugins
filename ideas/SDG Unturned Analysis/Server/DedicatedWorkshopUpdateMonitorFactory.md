### DedicatedWorkshopUpdateMonitorFactory

**Кратко:**  
Фабричный класс создания экземпляров монитора обновлений мастерской (`IDedicatedWorkshopUpdateMonitor`) для загруженного уровня.

**Что хранит:**
- Делегат создания кастомного монитора: `onCreateForLevel: CreateHandler`.

**Основные возможности:**
- Точка входа для сервера: `createForLevel(LevelInfo level)`.
  - Проверка разрешения мониторинга в конфиге (`WorkshopDownloadConfig.Should_Monitor_Updates`).
  - Вызов кастомного обработчика плагина (`onCreateForLevel`) или создание ванильного монитора `createDefaultForLevel`.
- Создание наблюдателя по умолчанию: `createDefaultForLevel`.
  - Сбор ID карты мастерской (`createMonitoredItemForLevel`).
  - Сбор всех серверных модов (`Provider.getServerWorkshopFileIDs`).
- Получение закэшированной временной метки предмета: `getCachedInitialTimestamp`.

**Что можно читать и менять:**
- Событие: `onCreateForLevel`.
- Статические методы: `createForLevel`, `createDefaultForLevel`, `createMonitoredItem`, `createMonitoredItemForLevel`.

**Неочевидные / полезные фичи:**
- Позволяет плагинам полностью заменить стандартный механизм перезагрузки при обновлении модов (например, отложить перезагрузку до окончания текущего раунда арены).

**Рекомендуемые методы:**
- Использовать для переопределения логики авто-рестарта при апдейтах модов.

**Ограничения:**
- Серверный фабричный класс.
