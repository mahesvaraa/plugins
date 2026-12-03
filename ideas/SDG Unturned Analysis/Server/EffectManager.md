### EffectManager

**Кратко:**  
Центральный статический фасад и сетевой менеджер жизненного цикла визуальных/аудио эффектов, а также движок кастомного серверного uGUI интерфейса (Sleek/uGUI UI Effects).

**Что хранит:**
- Радиусы репликации: `SMALL = 64f`, `MEDIUM = 128f`, `LARGE = 256f`, `INSANE = 512f`.
- Пул игровых объектов: `pool: GameObjectPoolDictionary`.
- Словарь активных кастомных UI-эффектов: `indexedUIEffects: Dictionary<short, GameObject>`.
- Делегаты клиентских событий:
  - `onEffectButtonClicked: EffectButtonClickedHandler` — клик игрока по кнопке кастомного UI.
  - `onEffectTextCommitted: EffectTextCommittedHandler` — подтверждение ввода текста (Enter) в поле ввода uGUI/TMP.
- Сетевые RPC методы NetPak.

**Основные возможности:**
- **Серверный спавн эффектов в мир**:
  - `sendEffect(...)` / `sendEffectReliable(...)` — широковещательная или адресная рассылка спавна эффекта по ID или GUID с масштабированием `uniformScale`/`scale`.
  - `triggerEffect(TriggerEffectParameters parameters)` — современный структурированный метод спавна с контролем сетевой фильтрации `relevantDistance`.
  - Очистка эффектов на клиентах: `ClearEffectByID_AllPlayers`, `ClearEffectByGuid_AllPlayers`, `askEffectClearByID`.
- **Серверный uGUI интерфейс для плагинов (UI Effects)**:
  - `sendUIEffect(ushort id, short key, ...)` / `SendUIEffect(EffectAsset asset, short key, ...)` — создание кастомного интерфейса на экране конкретного игрока или всех клиентов.
  - `sendUIEffectText(short key, ..., string childNameOrPath, string text)` — динамическое обновление текста в элементах Text / TextMeshProUGUI.
  - `sendUIEffectVisibility(short key, ..., string childNameOrPath, bool visible)` — скрытие/показ панелей интерфейса.
  - `sendUIEffectImageURL(short key, ..., string childNameOrPath, string url)` — удаленная загрузка картинок из интернета в компонент RawImage на клиенте.
  - Обработка кликов: клиент отправляет RPC `ReceiveEffectClicked`, вызывая серверный ивент `onEffectButtonClicked(player, buttonName)`.
  - Обработка ввода: клиент отправляет `ReceiveEffectTextCommitted`, вызывая серверный ивент `onEffectTextCommitted(player, fieldName, text)`.

**Что можно читать и менять:**
- Статические события: `onEffectButtonClicked`, `onEffectTextCommitted`.
- Статические методы: `sendEffect`, `sendEffectReliable`, `triggerEffect`, `SendUIEffect`, `sendUIEffectText`, `sendUIEffectVisibility`, `sendUIEffectImageURL`, `ClearEffectByGuid`.

**Неочевидные / полезные фичи:**
- Ключ `short key` при отправке UI-эффекта позволяет разделять независимые меню и оверлеи: если отправить два эффекта с разным `key`, они отображаются одновременно; если с одинаковым `key` — старый автоматически закрывается и заменяется новым.
- Поддерживает макросы автоформатирования горячих клавиш в текстах через `formatPluginHotkeysIntoUIEffect`.

**Рекомендуемые методы:**
- Использовать `EffectManager.triggerEffect` для вызова эффектов в игре и `EffectManager.SendUIEffect` для создания серверных HUD/GUI.

**Ограничения:**
- Потоконебезопасный Unity-менеджер; вызовы должны производиться из главного потока.
