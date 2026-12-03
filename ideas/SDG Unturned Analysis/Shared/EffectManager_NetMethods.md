### EffectManager_NetMethods

**Кратко:**  
Автоматически сгенерированный статический класс низкоуровневых NetPak RPC-сериализаторов для `EffectManager`.

**Что хранит:**
- Методы чтения и записи сетевых пакетов NetPak без сохранения состояния.

**Основные возможности:**
- Сериализация RPC-команд очистки эффектов: `ReceiveEffectClearById_Read / Write`, `ReceiveEffectClearByGuid_Read / Write`, `ReceiveEffectClearAll_Read / Write`.
- Сериализация вызовов создания эффектов с нормалями, позициями, вращением и масштабом:
  - `ReceiveEffectPointNormal_NonUniformScale_Read / Write`.
  - `ReceiveEffectPointNormal_UniformScale_Read / Write`.
  - `ReceiveEffectPoint_Read / Write`.
  - `ReceiveEffectPositionRotation_Read / Write`.
- Сериализация пакетов кастомного UI: аргументы текста (`ReceiveUIEffect1Arg..4Args`), видимости (`ReceiveUIEffectVisibility`), ссылок на картинки (`ReceiveUIEffectImageURL`), а также кликов кнопок (`ReceiveEffectClicked`) и ввода текста (`ReceiveEffectTextCommitted`).

**Что можно читать и менять:**
- Статические методы чтения (`*_Read`) и записи (`*_Write`).

**Неочевидные / полезные фичи:**
- Оптимизирует размер сетевого пакета: передает скалярный `float` при равномерном масштабировании или полный `Vector3 scale` только при несимметричной деформации модели эффекта.

**Рекомендуемые методы:**
- Вызывается автоматически сетевым движком игры при получении и отправке RPC.

**Ограничения:**
- Служебный сгенерированный сетевой код.
