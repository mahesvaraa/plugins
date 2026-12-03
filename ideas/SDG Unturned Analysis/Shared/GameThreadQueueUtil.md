### GameThreadQueueUtil

**Кратко:**  
Потокобезопасная служебная очередь для маршалинга и выполнения фоновых задач в главном игровом потоке Unity (`Main Thread Dispatcher`).

**Что хранит:**
- Внутренние поля:
  - `workItems: ConcurrentQueue<WorkItem>` — потокобезопасная очередь задач с коллбэками `WaitCallback` и параметрами `state`.
  - `instance: GameThreadQueueUtil` — синглтон-компонент с флагом `DontDestroyOnLoad`.

**Основные возможности:**
- Постановка задачи в очередь из любого фонового потока:
  `internal static void QueueGameThreadWorkItem(WaitCallback callback, object state)`
- Обработка задач в главном потоке внутри метода `Update()`: извлекает и вызывает задачи в контексте Unity API.

**Что можно читать и менять:**
- Статический метод: `QueueGameThreadWorkItem`.

**Неочевидные / полезные фичи:**
- Исключает ошибки `UnityException: get_transform can only be called from the main thread` при асинхронной загрузке ассетов, чтении веб-сокетов или сетевых запросах.

**Рекомендуемые методы:**
- Использовать при переносе данных из фоновых потоков ThreadPool в игровой мир Unity.

**Ограничения:**
- Внутренний служебный компонент (internal class).
