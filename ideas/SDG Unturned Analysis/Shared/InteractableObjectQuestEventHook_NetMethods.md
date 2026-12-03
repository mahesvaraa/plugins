### InteractableObjectQuestEventHook_NetMethods

**Кратко:**  
Автоматически сгенерированный статический класс NetPak кодогенерации RPC-вызовов для квестовых хуков `InteractableObjectQuestEventHook`.

**Что хранит:**
- Методы сериализации:
  - `ReceiveUsedNotification_Read` — чтение входящего сетевого пакета с получением ссылки на трансформ `Transform value` через `NetPakReader.ReadTransform`.
  - `ReceiveUsedNotification_Write` — запись ссылки на игровой трансформ через `NetPakWriter.WriteTransform`.

**Основные возможности:**
- Быстрая бинарная синхронизация квестовых триггеров карты.
- Вызов целевого метода `InteractableObjectQuestEventHook.ReceiveUsedNotification(value)`.

**Что можно читать и менять:**
- Внутренние сгенерированные методы NetPak.

**Неочевидные / полезные фичи:**
- Использование `WriteTransform` позволяет адресовать статические объекты карты без назначения индивидуальных `NetId`.

**Рекомендуемые методы:**
- Использовать для изучения адресации объектов карты в сетевых пакетах NetPak.

**Ограничения:**
- Сгенерированный служебный класс.
