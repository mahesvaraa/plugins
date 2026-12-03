### DeployBarricadeRequestHandler

**Кратко:**  
Серверный делегат валидации и перехвата запросов на установку баррикад, турелей, генераторов, ящиков и кроватей (`BarricadeManager.onDeployBarricadeRequested`).

**Что хранит:**
- Сигнатуру вызова:
  `(Barricade barricade, ItemBarricadeAsset asset, Transform hit, ref Vector3 point, ref float angle_x, ref float angle_y, ref float angle_z, ref ulong owner, ref ulong group, ref bool shouldAllow)`.

**Основные возможности:**
- Перехват установки баррикады до её спавна в мире и сохранения в файл региона.
- Запрет размещения: установка `shouldAllow = false` (запрет стройки в сейфзонах, на дорогах, в чужих приватах, в текстурах или на технике).
- Модификация координат и углов поворота: изменение `ref point`, `ref angle_x`, `ref angle_y`, `ref angle_z` (выравнивание по сетке, авто-привязка).
- Подмена владельца и группы: изменение `ref owner`, `ref group` (привязка к клану, передача серверному боту).

**Что можно читать и менять:**
- Входные параметры: `barricade`, `asset`, `hit` (поверхность/транспорт, на который ставят баррикаду).
- Модифицируемые аргументы: `ref point`, `ref angle_x`, `ref angle_y`, `ref angle_z`, `ref owner`, `ref group`, `ref shouldAllow`.

**Неочевидные / полезные фичи:**
- Анализируя параметр `hit`, можно выборочно запретить установку определенных предметов на транспортные средства (например, запрет турелей на вертолетах или кроватей на машинах).

**Рекомендуемые методы:**
- Подписка: `BarricadeManager.onDeployBarricadeRequested += OnDeployBarricadeRequested`.

**Ограничения:**
- Вызывается строго на стороне сервера.
