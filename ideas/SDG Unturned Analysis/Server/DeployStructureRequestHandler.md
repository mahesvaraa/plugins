### DeployStructureRequestHandler

**Кратко:**  
Серверный делегат валидации и перехвата запросов на строительство фундаментальных конструкций баз — стен, полов, крыш и столбов (`StructureManager.onDeployStructureRequested`).

**Что хранит:**
- Сигнатуру вызова:
  `(Structure structure, ItemStructureAsset asset, ref Vector3 point, ref float angle_x, ref float angle_y, ref float angle_z, ref ulong owner, ref ulong group, ref bool shouldAllow)`.

**Основные возможности:**
- Перехват постройки структуры до её появления в мире.
- Запрет возведения баз: установка `shouldAllow = false` (ограничение высоты скай-баз, запрет строительства в городах, на военных объектах или в чужих регионах).
- Корректировка геометрии: изменение координат `ref point` и углов поворота `ref angle_*`.
- Назначение владельца: изменение `ref owner`, `ref group`.

**Что можно читать и менять:**
- Входные параметры: `structure`, `asset`.
- Модифицируемые аргументы: `ref point`, `ref angle_x`, `ref angle_y`, `ref angle_z`, `ref owner`, `ref group`, `ref shouldAllow`.

**Неочевидные / полезные фичи:**
- Ключевой инструмент для серверных плагинов приватов территорий, клановых зон и систем строительных лимитов на игрока/команду.

**Рекомендуемые методы:**
- Подписка: `StructureManager.onDeployStructureRequested += OnDeployStructureRequested`.

**Ограничения:**
- Вызывается строго на стороне сервера.
