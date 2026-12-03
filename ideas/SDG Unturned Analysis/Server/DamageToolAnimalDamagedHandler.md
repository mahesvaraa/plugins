### DamageToolAnimalDamagedHandler

**Кратко:**  
Устаревший серверный делегат перехвата события нанесения урона животным (`DamageTool.animalDamaged`).

**Что хранит:**
- Сигнатуру вызова:
  `(Animal animal, ref Vector3 direction, ref float damage, ref float times, ref bool canDamage)`.

**Основные возможности:**
- Перехват урона животному до его применения.
- Блокировка урона: установка `canDamage = false`.
- Корректировка направления и объема урона: изменение `ref damage` и `ref times`.

**Что можно читать и менять:**
- Входной параметр: `animal`.
- Модифицируемые аргументы: `ref direction`, `ref damage`, `ref times`, `ref canDamage`.

**Неочевидные / полезные фичи:**
- Позволяет защищать питомцев или квестовых животных от урона игроков на сервере.

**Рекомендуемые методы:**
- Рекомендуется заменять на современное событие `DamageTool.damageAnimalRequested`.

**Ограничения:**
- Помечен атрибутом `[Obsolete]`.
