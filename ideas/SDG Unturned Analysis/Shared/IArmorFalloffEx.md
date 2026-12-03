### IArmorFalloffEx

**Кратко:**  
Статический класс методов расширения для интерфейса снижения урона броней `IArmorFalloff`, реализующий математический расчет баллистического множителя и парсинг ассетов.

**Что хранит:**
- Статические методы расширения (Extension Methods).

**Основные возможности:**
- Расчет множителя урона:
  `public static float GetArmorFalloffMultiplier(this IArmorFalloff instance, float distance)`
  - Если механика отключена (`MaxRange < -0.5f`), возвращает 1f (полный урон).
  - В противном случае рассчитывает линейную интерполяцию:
    `t = Mathf.InverseLerp(instance.ArmorFalloffRange, instance.ArmorFalloffMaxRange, distance)`
    и возвращает `Mathf.Lerp(1f, instance.ArmorFalloffMultiplier, t)`.
- Валидация показа хитмаркера:
  `DoesArmorFalloffShowHitmarker(distance)` — скрывает хитмаркер попадания, если урон на такой дистанции полностью нивелирован броней (`Multiplier <= 0`).
- Загрузка из конфигурационных файлов ассетов:
  `PopulateArmorFalloff` — считывает строки `"Armor_FalloffMaxRange"`, `"Armor_FalloffRange"` и `"Armor_FalloffMultiplier"`.

**Что можно читать и менять:**
- Статические методы расширения.

**Неочевидные / полезные фичи:**
- Обеспечивает плавное падение урона без ступенчатых скачков на границах дистанций благодаря комбинации `InverseLerp` и `Lerp`.

**Рекомендуемые методы:**
- Использовать при расчете урона оружия по защищенным целям.

**Ограничения:**
- Методы расширения интерфейса.
