### Attachments

**Кратко:**  
Unity-компонент стрелкового оружия, управляющий визуальными моделями и точками крепления (хуками) оружейных модулей/обвесов: прицелов, глушителей/стволов, рукояток, тактических блоков (ЛЦУ/фонари) и магазинов.

**Что хранит:**
- Ассет оружия (`gunAsset: ItemGunAsset`) и скин (`skinAsset: SkinAsset`).
- Идентификаторы установленных модулей: `sightID`, `tacticalID`, `gripID`, `barrelID`, `magazineID`.
- Ассеты модулей: `sightAsset`, `tacticalAsset`, `gripAsset`, `barrelAsset`, `magazineAsset`.
- Трансформы инстанциированных моделей: `sightModel`, `tacticalModel`, `gripModel`, `barrelModel`, `magazineModel`.
- Иерархию точек привязки (хуков) модели оружия:
  - Крепления модулей: `sightHook`, `tacticalHook`, `gripHook`, `barrelHook`, `magazineHook`.
  - Точки визуала и стрельбы: `viewHook`, `ejectHook` (гильзы), `lightHook` / `light2Hook` (свет/лазер), `aimHook` (мушка/целик), `scopeHook` (оптический прицел), `reticuleHook` (сетка прицела).
  - Хваты рук персонажа: `leftHook`, `rightHook`, `nockHook`, `restHook`.
  - Тетива/трос лука: `rope: LineRenderer`.
- Флаги скинов и уничтожения коллайдеров: `isSkinned`, `shouldDestroyColliders`.

**Основные возможности:**
- Парсинг 10 байт метаданных состояния предмета инвентаря в ID обвесов: `parseFromItemState(byte[] state, out sight, out tactical, out grip, out barrel, out magazine)`.
- Динамическая установка и замена модулей: `updateSight`, `updateTactical`, `updateGrip`, `updateBarrel`, `updateMagazine`.
- Спавн моделей модулей из ассетов, привязка к соответствующим хукам оружия и удаление лишних коллайдеров.
- Применение скинов оружия к обвесам через `applyVisual()` и `HighlighterTool.rematerialize`.
- Вызов хуков событий модулей через `GunAttachmentEventHook`.

**Что можно читать и менять:**
- Чтение свойств установленных модулей: `sightID`, `sightAsset`, `sightModel` и аналогично для tactical, grip, barrel, magazine.
- Точки привязки для выравнивания камеры и рук: `aimHook`, `scopeHook`, `leftHook`, `rightHook`.
- Статический метод разбора байтов состояния предмета: `Attachments.parseFromItemState(...)`.

**Неочевидные / полезные фичи:**
- Структура первых 10 байт массива `state` оружия в инвентаре:
  - Байты 0..1: Sight ID (`UInt16`)
  - Байты 2..3: Tactical ID (`UInt16`)
  - Байты 4..5: Grip ID (`UInt16`)
  - Байты 6..7: Barrel ID (`UInt16`)
  - Байты 8..9: Magazine ID (`UInt16`)
- `aimHook` и `scopeHook` критически важны для системы прицеливания: координаты этих точек определяют точное положение камеры при прицеливании (ADS).
- Поддерживает луки и арбалеты: динамически натягивает тетиву через компонент `LineRenderer rope` между точками плеч лука и стрелы.

**Рекомендуемые методы:**
- Для десериализации обвесов из предмета: `parseFromItemState(item.state, ...)`.
- Для обновления визуалов оружия: `updateGun(...)` и методы `updateSight(...)` / `updateMagazine(...)`.

**Ограничения:**
- Визуальный компонент Unity. На выделенном сервере используется в основном для чтения хуков выстрела (`ejectHook`, `barrelHook`), если оружие инстанциировано в мире.
