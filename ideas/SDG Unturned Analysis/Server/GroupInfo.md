### GroupInfo

**Кратко:**  
Серверная модель данных внутриигровой динамической группы (клана) игроков.

**Что хранит:**
- Данные группы:
  - `groupID: CSteamID` — уникальный 64-битный идентификатор группы в рамках сохранения мира.
  - `name: string` — отображаемое название группы/клана.
  - `members: uint` — количество активных участников в группе.

**Основные возможности:**
- Проверка ограничений на размер группы:
  - `useMaxGroupMembersLimit: bool` — активно ли ограничение сервера (`Provider.modeConfigData.Gameplay.Max_Group_Members != 0`).
  - `hasSpaceForMoreMembersInGroup: bool` — есть ли свободные слоты для принятия нового участника (`members < Max_Group_Members`).
- Инициализация: `GroupInfo(CSteamID newGroupID, string newName, uint newMembers)`.

**Что можно читать и менять:**
- Свойства: `groupID`, `name`, `members`, `hasSpaceForMoreMembersInGroup`.

**Неочевидные / полезные фичи:**
- Если `Max_Group_Members == 0`, лимит участников полностью отключен, и `hasSpaceForMoreMembersInGroup` всегда возвращает `true`.

**Рекомендуемые методы:**
- Использовать для чтения данных кланов в серверных плагинах.

**Ограничения:**
- Модель данных группы.
