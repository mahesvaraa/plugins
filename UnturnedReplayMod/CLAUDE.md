# Технический план реализации плагина: UnturnedReplay (Серверные реплеи и Killcam)

> **Целевая платформа:** Unturned Dedicated Server (U3-SDK `Assembly-CSharp`), OpenMod (`OpenMod.Unturned`), Harmony (`Lib.Harmony`), `UniTask`.  
> **Режим работы:** Полностью серверный плагин (клиентские моды **не требуются**).  
> **Проверено по исходникам:** `SmartlyDressedGames/U3-SDK` (`Assets/Runtime/Assembly-CSharp`).

---

## 1. Главная архитектурная идея: Packet-Only Ghost Actors

В отличие от AI-ботов (которые добавляются в `Provider.clients` и существуют как реальные серверные `Player` / `GameObject`), актёров реплея **НЕЛЬЗЯ** добавлять в `Provider.clients` и спавнить как объекты на сервере. Иначе их увидят все игроки, на них будут реагировать зомби, пули, античит и статистика онлайна.

**Правильная архитектура:**
1. **Запись (Recording):** плагин пассивно читает состояние реальных игроков (20 Гц в кольцевой буфер + события через нативные колбэки и Harmony Postfix) и складывает в компактные структуры в памяти или бинарный файл `.ureplay`.
2. **Воспроизведение (Playback):** плагин **не создаёт `GameObject` на сервере**. Вместо этого он отправляет стандартные клиентские сетевые пакеты Unturned (`EClientMessage.PlayerConnected`, `PlayerManager.SendPlayerStates`, `ClientInstanceMethod`) **точечно на `ITransportConnection` одного конкретного зрителя**.
3. **Клиент зрителя сам рендерит сцену:** клиент Unturned получает пакеты и автоматически создаёт 3D-модели «призраков» с их внешностью, одеждой, анимациями, стойками, оружием, звуками/вспышками выстрелов, трассерами и рэгдоллом смерти — причём **никто кроме зрителя их не видит**.
4. **Завершение:** плагин отправляет зрителю `EClientMessage.PlayerDisconnected` с `BaseNetId` каждого призрака — клиент зрителя чисто удаляет все модели.

---

## 2. Структура проекта

```text
UnturnedReplay/
├── UnturnedReplay.csproj
├── openmod.plugin.yaml
├── config.yaml
├── UnturnedReplayPlugin.cs              # Точка входа OpenMod, инициализация Harmony
├── Models/
│   ├── ReplayClip.cs                    # Метаданные клипа, актёры, тики, события
│   ├── ReplayActorProfile.cs            # Внешность, косметика, стартовая одежда и экипировка
│   ├── ActorFrameSample.cs              # readonly struct: позиция, pitch, yaw (без нагрузки на GC)
│   └── ReplayEvent.cs                   # Дискретные события с таймстампом
├── Recording/
│   ├── RingBufferRecorder.cs            # Постоянная запись последних N секунд для Killcam
│   ├── ClipRecorderService.cs           # Ручная запись клипов (/replay start / stop)
│   └── ReplaySerializer.cs              # Бинарное сохранение/загрузка (.ureplay + GZipStream)
├── Network/
│   ├── NetIdBlockPool.cs                # Пул переиспользуемых блоков по 17 NetId (без утечек)
│   ├── GhostActorNetHandle.cs           # BaseNetId (+0..+16), ActiveUseableNetId, byte ChannelId
│   ├── NetMethodCache.cs                # Кэш ClientInstanceMethod, ClientStaticMethod и PlayerManager.seq
│   └── ReplayPacketSender.cs            # Вся низкоуровневая отправка пакетов зрителю
├── Playback/
│   ├── ReplayPlaybackManager.cs         # Активные сессии просмотра по SteamID зрителя
│   ├── ReplaySession.cs                 # Тик, интерполяция, пауза, скорость (0.25x..2x), Seek
│   └── ViewerController.cs              # Защита зрителя, телепорт в зону, возврат назад
├── Patches/
│   └── ReplayCapturePatches.cs          # Harmony Postfix-патчи на выстрелы, анимации, урон
└── Commands/
    ├── ReplayCommand.cs                 # /replay testghost | start | stop | save | load | play | pause | speed | seek | list
    └── KillcamCommand.cs                # /killcam
```

---

## 3. Модели данных (минимизация аллокаций GC)

### 3.1. `ActorFrameSample` (`readonly struct`)
```csharp
public readonly struct ActorFrameSample
{
    public readonly ushort ActorIndex; // индекс в ReplayClip.Actors
    public readonly Vector3 Position;
    public readonly byte Pitch;        // 0..180, 90 = прямо вперёд (формат PlayerStateUpdate.angle)
    public readonly byte Yaw;          // 0..255 (формат MeasurementTool.angleToByte / PlayerStateUpdate.rot)
}
```

### 3.2. `ReplayTick`
```csharp
public sealed class ReplayTick
{
    public float Timestamp;            // секунды от начала клипа
    public ActorFrameSample[] Samples; // снимки позиций актёров в этом тике
}
```

### 3.3. `ReplayEventType` и `ReplayEvent`
Дискретные события пишутся только при факте изменения (delta-encoding), а не каждый тик:
* `StanceChanged` — `EPlayerStance`
* `LeanChanged` — `byte` (`0` = нет, `1` = влево, `2` = вправо)
* `GesturePlayed` — `EPlayerGesture`
* `ClothingChanged` — слот (`Shirt/Pants/Hat/Backpack/Vest/Mask/Glasses`), `Guid AssetGuid`, `byte Quality`, `byte[] State`
* `Equip` — `byte Page, byte X, byte Y, Guid AssetGuid, byte Quality, byte[] State`
* `Dequip` — очистка рук (`Page = 255`, `AssetGuid = Guid.Empty`)
* `GunShoot` — выстрел из текущего `UseableGun`
* `GunProject` — `Vector3 Origin, Vector3 Direction, ushort BarrelId, ushort MagazineId` (визуальный трассер/снаряд)
* `GunReload` — `bool Hammer`
* `GunAimStart` / `GunAimStop`
* `ActorDamaged` — `byte DamageAmount, Vector3 Direction`
* `ActorDied` — `Vector3 RagdollForce, ERagdollEffect RagdollEffect`
* `ActorRevived` — `Vector3 Position, byte Angle` (критично для перемотки назад и повторной смерти в одном клипе)
* `WorldEffect` — `Guid EffectGuid, Vector3 Position` (взрывы, гранаты, попадания)

### 3.4. `ReplayActorProfile`
Снимается с `SteamPlayer` и `PlayerClothing` в момент первого появления игрока в записи:
* `OriginalSteamId`, `PlayerName`, `CharacterName`, `NickName`, `GroupId`, `IsPro`
* `Face`, `Hair`, `Beard`, `Skin`, `Color`, `MarkerColor`, `BeardColor`, `IsLeftHanded`
* Косметика: `shirtItem`, `pantsItem`, `hatItem`, `backpackItem`, `vestItem`, `maskItem`, `glassesItem`, `skinItems[]`, `skinTags[]`, `skinDynamicProps[]`, `skillset`, `language`
* Начальная игровая одежда (7 слотов: `Guid`, `Quality`, `State`), начальная стойка (`EPlayerStance`), начальный предмет в руках (`Equip`).

---

## 4. Сбор данных: точные точки перехвата в U3-SDK

### 4.1. Периодический сэмплинг (20 Гц / каждые 50 мс)
Выполняется строго в главном потоке Unity (`UniTask` / `FixedUpdate`). Для каждого реального клиента в `Provider.clients`:
* **Позиция и углы (1-в-1 как в `PlayerManager.SendPlayerStates_Write`):**
  ```csharp
  Vector3 pos;
  byte pitch;
  byte yaw;
  if (player.movement.hasMostRecentlyAddedUpdate)
  {
      PlayerStateUpdate state = player.movement.mostRecentlyAddedUpdate;
      pos = state.pos;
      pitch = state.angle;
      yaw = state.rot;
  }
  else
  {
      pos = player.transform.position;
      pitch = (byte)Mathf.Clamp(Mathf.RoundToInt(player.look.pitch), 0, 180);
      yaw = MeasurementTool.angleToByte(player.transform.rotation.eulerAngles.y);
  }
  ```
* **Отслеживание дельт (кэшировать последнее значение на игрока):**
  * `player.stance.stance` -> при изменении писать `StanceChanged`
  * `player.animator.lean` -> при изменении писать `LeanChanged`

### 4.2. События и Harmony Postfix-патчи (`ReplayCapturePatches.cs`)
1. **Экипировка:**
   * Подписка на `PlayerEquipment.OnUseableChanged_Global` (или Postfix на `PlayerEquipment.ReceiveEquip` / `ServerEquip` и `dequip`).
   * Фиксировать `equipment.equippedPage`, `equipped_x`, `equipped_y`, `equipment.asset?.GUID ?? Guid.Empty`, `equipment.quality`, `(byte[])equipment.state.Clone()`.
2. **Стрельба, трассеры, перезарядка, прицел (`UseableGun`):**
   * Harmony Postfix на серверный метод стрельбы `UseableGun.fire()` -> записывать `GunShoot`.
   * Подписка на `UseableGun.onBulletSpawned` (или Postfix там, где вызывается `SendPlayProject`) -> записывать `GunProject(origin, direction, barrelId, magazineId)`.
   * Postfix на серверную перезарядку (`ReceiveReloadRequest` / `askReload`) -> `GunReload`.
   * Отслеживание `useableGun.isAiming` -> `GunAimStart` / `GunAimStop`.
3. **Жесты (`PlayerAnimator`):**
   * `PlayerAnimator.OnGestureChanged_Global` (или Postfix на `PlayerAnimator.sendGesture`).
4. **Одежда (`PlayerClothing`):**
   * События на `player.clothing`: `onShirtUpdated`, `onPantsUpdated`, `onHatUpdated`, `onBackpackUpdated`, `onVestUpdated`, `onMaskUpdated`, `onGlassesUpdated`.
5. **Смерть и возрождение (`PlayerLife`):**
   * `PlayerLife.onPlayerDied` / Postfix на `PlayerLife.doDamage` (при переходе в `isDead == true`) -> `ActorDied(ragdoll, ragdollEffect)`.
   * `PlayerLife.onPlayerLifeUpdated` / Postfix на `SendRevive` -> `ActorRevived(pos, angle)`.

---

## 5. Низкоуровневый сетевой протокол (точное соответствие U3-SDK)

Все пространства имён: `SDG.Unturned`, `SDG.NetPak`, `SDG.NetTransport`, `Steamworks`, `UnityEngine`.

### 5.1. Выделение `NetId` и таблица смещений `GhostActorNetHandle`
Unturned выделяет на одного игрока блок ровно из **17 последовательных `NetId`** (`Provider.ClaimNetIdBlockForNewPlayer()` вызывает `NetIdRegistry.ClaimBlock(17)`).

> **Важно про утечку `NetId`:** `NetIdRegistry` не имеет `ReleaseBlock`. Поскольку для призраков мы **не вызываем** `NetIdRegistry.Assign(...)`, создайте собственный пул `NetIdBlockPool` (`Queue<NetId>`): при первом запросе вызывайте `NetIdRegistry.ClaimBlock(17)`, а по завершении сессии реплея возвращайте `BaseNetId` обратно в очередь пула для переиспользования! Аналогично пулируйте одиночные `NetId` для `Useable` (`NetIdRegistry.Claim()`).

**Точная таблица смещений из `Player.AssignNetIdBlock(NetId baseId)` в U3-SDK:**

| Смещение | Компонент | Где используется в реплее |
|---|---|---|
| `baseId + 0` | `SteamPlayer` | `EClientMessage.PlayerConnected`, `EClientMessage.PlayerDisconnected` |
| `baseId + 1` | `Player` | — |
| `baseId + 2` | `Player.transform` | — |
| `baseId + 3` | `PlayerAnimator` | `ReceiveLean`, `ReceiveGesture` |
| `baseId + 4` | `PlayerClothing` | `ReceiveWearShirt`, `ReceiveWearPants`, `ReceiveWearHat`, `ReceiveWearBackpack`, `ReceiveWearVest`, `ReceiveWearMask`, `ReceiveWearGlasses` |
| `baseId + 5` | `PlayerCrafting` | — |
| `baseId + 6` | `PlayerEquipment` | `ReceiveEquip`, `ReceiveUpdateState`, `ReceiveSlot` |
| `baseId + 7` | `PlayerInput` | — |
| `baseId + 8` | `PlayerInteract` | — |
| `baseId + 9` | `PlayerInventory` | — |
| `baseId + 10` | `PlayerLife` | `ReceiveDead`, `ReceiveRevive`, `ReceiveDamagedEvent` |
| `baseId + 11` | `PlayerLook` | — |
| `baseId + 12` | `PlayerMovement` | — |
| `baseId + 13` | `PlayerQuests` | — |
| `baseId + 14` | `PlayerSkills` | — |
| `baseId + 15` | `PlayerStance` | `ReceiveStance` |
| `baseId + 16` | `PlayerVoice` | — |

*(Вспомогательный метод для смещения: `new NetId(baseId.id + offset)`.)*

### 5.2. Уникальный `byte ChannelId` и `FakeSteamId`
* `ChannelId` используется клиентом в `PlayerManager.ReceivePlayerStates` (`PlayerTool.findSteamPlayerByChannel(id)`).
* **Правило выделения:** перебирать `byte` сверху вниз (`254, 253, 252, ...`), пропуская все `channel`, занятые реальными игроками из `Provider.clients` и другими призраками в текущей сессии зрителя.
* **`FakeSteamId`:** генерировать уникальный ID (например, `new CSteamID(76561199000000000UL + ghostCounter)`). **КРИТИЧНО:** `FakeSteamId` никогда не должен совпадать со `SteamID` самого зрителя (иначе клиент примет призрака за локального игрока и сломает камеру!).

---

### 5.3. Пакет спавна призрака (`EClientMessage.PlayerConnected`)
Точный бинарный формат взят из `Provider.WriteConnectedMessage(NetPakWriter, SteamPlayer, SteamPlayer)` в U3-SDK. Порядок записи **нельзя менять ни на один бит**:

```csharp
public void SendSpawnGhost(
    ITransportConnection viewerConnection,
    GhostActorNetHandle ghost,
    ReplayActorProfile profile,
    Vector3 initialPos,
    byte initialYaw)
{
    NetMessages.SendMessageToClient(
        EClientMessage.PlayerConnected,
        ENetReliability.Reliable,
        viewerConnection,
        (NetPakWriter writer) =>
        {
            writer.WriteNetId(ghost.BaseNetId);            // SteamPlayer NetId (+0)
            writer.WriteSteamID(ghost.FakeSteamId);        // CSteamID (!= viewer SteamID)
            writer.WriteUInt8(0);                          // characterID
            writer.WriteString(profile.PlayerName);        // playerName
            writer.WriteString(profile.CharacterName);     // characterName
            writer.WriteClampedVector3(initialPos);        // стартовая позиция
            writer.WriteUInt8(initialYaw);                 // стартовый yaw
            writer.WriteBit(profile.IsPro);                // isPro
            writer.WriteBit(false);                        // isAdmin
            writer.WriteUInt8(ghost.ChannelId);            // byte channel (254, 253...)
            writer.WriteSteamID(profile.GroupId);          // group
            writer.WriteString(profile.NickName);          // nickName
            writer.WriteUInt8(profile.Face);               // face
            writer.WriteUInt8(profile.Hair);               // hair
            writer.WriteUInt8(profile.Beard);              // beard
            writer.WriteColor32RGB(profile.Skin);          // skin
            writer.WriteColor32RGB(profile.Color);         // color
            writer.WriteColor32RGB(profile.MarkerColor);   // markerColor
            writer.WriteColor32RGB(profile.BeardColor);    // BeardColor
            writer.WriteBit(profile.IsLeftHanded);         // IsLeftHanded
            writer.WriteInt32(profile.ShirtItem);          // cosmetic shirt
            writer.WriteInt32(profile.PantsItem);          // cosmetic pants
            writer.WriteInt32(profile.HatItem);            // cosmetic hat
            writer.WriteInt32(profile.BackpackItem);       // cosmetic backpack
            writer.WriteInt32(profile.VestItem);           // cosmetic vest
            writer.WriteInt32(profile.MaskItem);           // cosmetic mask
            writer.WriteInt32(profile.GlassesItem);        // cosmetic glasses

            int[] skinItems = profile.SkinItems ?? Array.Empty<int>();
            writer.WriteUInt8((byte)skinItems.Length);
            foreach (int skin in skinItems) writer.WriteInt32(skin);

            string[] skinTags = profile.SkinTags ?? Array.Empty<string>();
            writer.WriteUInt8((byte)skinTags.Length);
            foreach (string tag in skinTags) writer.WriteString(tag);

            string[] skinDynProps = profile.SkinDynamicProps ?? Array.Empty<string>();
            writer.WriteUInt8((byte)skinDynProps.Length);
            foreach (string prop in skinDynProps) writer.WriteString(prop);

            writer.WriteEnum(profile.Skillset);            // EPlayerSkillset
            writer.WriteString(profile.Language ?? "English");
        });
}
```

Сразу после `SendSpawnGhost` отправить:
1. Начальную игровую одежду (`PlayerClothing.ReceiveWear*` с `playEffect = false`).
2. Начальную стойку (`PlayerStance.ReceiveStance`).
3. Начальный предмет в руках (`PlayerEquipment.ReceiveEquip`), если он есть.

---

### 5.4. Пакет удаления призрака (`EClientMessage.PlayerDisconnected`)
```csharp
public void SendDespawnGhost(ITransportConnection viewerConnection, GhostActorNetHandle ghost)
{
    NetMessages.SendMessageToClient(
        EClientMessage.PlayerDisconnected,
        ENetReliability.Reliable,
        viewerConnection,
        (NetPakWriter writer) =>
        {
            writer.WriteNetId(ghost.BaseNetId);
        });
}
```

---

### 5.5. Обновление позиций призраков (`PlayerManager.SendPlayerStates`) — ВАЖНО ПРО `seq`!

В `PlayerManager.ReceivePlayerStates` на клиенте выполняется строгое сравнение:
```csharp
uint newSeq;
reader.ReadUInt32(out newSeq);
if (newSeq <= seq) return;
seq = newSeq;
```
**Если отправить свой `seq`, пакеты реплея будут отброшены (или сломают синхронизацию реальных игроков у зрителя)!**

**Обязательное решение:**
1. В `NetMethodCache` получить через reflection приватные статические поля `PlayerManager`:
   ```csharp
   private static readonly FieldInfo s_PlayerManagerSeqField =
       typeof(PlayerManager).GetField("seq", BindingFlags.Static | BindingFlags.NonPublic);

   private static readonly ClientStaticMethod s_SendPlayerStates =
       ClientStaticMethod.Get(PlayerManager.ReceivePlayerStates);
   ```
2. Перед каждой отправкой пакета позиций в `ReplayPacketSender` (строго в main thread):
   ```csharp
   uint nextSeq = (uint)s_PlayerManagerSeqField.GetValue(null) + 1u;
   s_PlayerManagerSeqField.SetValue(null, nextSeq);

   s_SendPlayerStates.Invoke(ENetReliability.Unreliable, viewerConnection, (NetPakWriter writer) =>
   {
       writer.WriteUInt32(nextSeq);
       writer.WriteUInt16((ushort)ghostStates.Count);
       foreach (var gs in ghostStates)
       {
           writer.WriteUInt8(gs.ChannelId);
           writer.WriteClampedVector3(gs.Position);
           writer.WriteUInt8(gs.Pitch);
           writer.WriteUInt8(gs.Yaw);
       }
   });
   ```
Так как используется родной `ReceivePlayerStates`, клиент Unturned автоматически применяет встроенный `NetworkSnapshotBuffer` — движение призраков будет идеально плавным.

---

### 5.6. Все `ClientInstanceMethod` для управления призраком (`NetMethodCache.cs`)

Создаются один раз в `static readonly` полях через публичный `ClientInstanceMethod<...>.Get(...)` (без reflection!):

```csharp
// Стойка (BaseNetId + 15)
public static readonly ClientInstanceMethod<EPlayerStance> SendStance =
    ClientInstanceMethod<EPlayerStance>.Get(typeof(PlayerStance), nameof(PlayerStance.ReceiveStance));

// Аниматор: наклоны и жесты (BaseNetId + 3)
public static readonly ClientInstanceMethod<byte> SendLean =
    ClientInstanceMethod<byte>.Get(typeof(PlayerAnimator), nameof(PlayerAnimator.ReceiveLean));
public static readonly ClientInstanceMethod<EPlayerGesture> SendGesture =
    ClientInstanceMethod<EPlayerGesture>.Get(typeof(PlayerAnimator), nameof(PlayerAnimator.ReceiveGesture));

// Одежда (BaseNetId + 4)
public static readonly ClientInstanceMethod<Guid, byte, byte[], bool> SendWearShirt =
    ClientInstanceMethod<Guid, byte, byte[], bool>.Get(typeof(PlayerClothing), nameof(PlayerClothing.ReceiveWearShirt));
public static readonly ClientInstanceMethod<Guid, byte, byte[], bool> SendWearPants =
    ClientInstanceMethod<Guid, byte, byte[], bool>.Get(typeof(PlayerClothing), nameof(PlayerClothing.ReceiveWearPants));
public static readonly ClientInstanceMethod<Guid, byte, byte[], bool> SendWearHat =
    ClientInstanceMethod<Guid, byte, byte[], bool>.Get(typeof(PlayerClothing), nameof(PlayerClothing.ReceiveWearHat));
public static readonly ClientInstanceMethod<Guid, byte, byte[], bool> SendWearBackpack =
    ClientInstanceMethod<Guid, byte, byte[], bool>.Get(typeof(PlayerClothing), nameof(PlayerClothing.ReceiveWearBackpack));
public static readonly ClientInstanceMethod<Guid, byte, byte[], bool> SendWearVest =
    ClientInstanceMethod<Guid, byte, byte[], bool>.Get(typeof(PlayerClothing), nameof(PlayerClothing.ReceiveWearVest));
public static readonly ClientInstanceMethod<Guid, byte, byte[], bool> SendWearMask =
    ClientInstanceMethod<Guid, byte, byte[], bool>.Get(typeof(PlayerClothing), nameof(PlayerClothing.ReceiveWearMask));
public static readonly ClientInstanceMethod<Guid, byte, byte[], bool> SendWearGlasses =
    ClientInstanceMethod<Guid, byte, byte[], bool>.Get(typeof(PlayerClothing), nameof(PlayerClothing.ReceiveWearGlasses));

// Экипировка (BaseNetId + 6)
// При экипировке оружия передать ghost.ActiveUseableNetId (выделенный через NetIdRegistry.Claim()).
// При снятии: page = 255, x = 0, y = 0, guid = Guid.Empty, quality = 0, state = Array.Empty<byte>(), useableNetId = NetId.INVALID.
public static readonly ClientInstanceMethod<byte, byte, byte, Guid, byte, byte[], NetId> SendEquip =
    ClientInstanceMethod<byte, byte, byte, Guid, byte, byte[], NetId>.Get(typeof(PlayerEquipment), nameof(PlayerEquipment.ReceiveEquip));

// Стрельба и оружие (целевой NetId = ghost.ActiveUseableNetId!)
public static readonly ClientInstanceMethod SendPlayShoot =
    ClientInstanceMethod.Get(typeof(UseableGun), nameof(UseableGun.ReceivePlayShoot));
public static readonly ClientInstanceMethod<Vector3, Vector3, ushort, ushort> SendPlayProject =
    ClientInstanceMethod<Vector3, Vector3, ushort, ushort>.Get(typeof(UseableGun), nameof(UseableGun.ReceivePlayProject));
public static readonly ClientInstanceMethod<bool> SendPlayReload =
    ClientInstanceMethod<bool>.Get(typeof(UseableGun), nameof(UseableGun.ReceivePlayReload));
public static readonly ClientInstanceMethod SendPlayAimStart =
    ClientInstanceMethod.Get(typeof(UseableGun), nameof(UseableGun.ReceivePlayAimStart));
public static readonly ClientInstanceMethod SendPlayAimStop =
    ClientInstanceMethod.Get(typeof(UseableGun), nameof(UseableGun.ReceivePlayAimStop));

// Смерть / рэгдолл / воскрешение при перемотке (BaseNetId + 10)
public static readonly ClientInstanceMethod<Vector3, ERagdollEffect> SendDead =
    ClientInstanceMethod<Vector3, ERagdollEffect>.Get(typeof(PlayerLife), nameof(PlayerLife.ReceiveDead));
public static readonly ClientInstanceMethod<Vector3, byte> SendRevive =
    ClientInstanceMethod<Vector3, byte>.Get(typeof(PlayerLife), nameof(PlayerLife.ReceiveRevive));
```

Пример вызова на одного зрителя:
```csharp
NetMethodCache.SendStance.Invoke(ghost.StanceNetId, ENetReliability.Reliable, viewerConnection, EPlayerStance.CROUCH);
NetMethodCache.SendPlayShoot.Invoke(ghost.ActiveUseableNetId, ENetReliability.Unreliable, viewerConnection);
```

---

## 6. Логика воспроизведения (`ReplaySession` и `ViewerController`)

### 6.1. Интерполяция и скорость (`0.25x / 0.5x / 1.0x / 2.0x`)
* `ReplaySession` тикает на 20 Гц (каждые 50 мс) в главном потоке.
* `CurrentTime += deltaTime * PlaybackSpeed`.
* Для каждого актёра находим два соседних тика `tickA` и `tickB`, такие что `tickA.Timestamp <= CurrentTime <= tickB.Timestamp`.
* Вычисляем `t = Mathf.InverseLerp(tickA.Timestamp, tickB.Timestamp, CurrentTime)`:
  * `pos = Vector3.Lerp(sampleA.Position, sampleB.Position, t)`
  * `pitch = (byte)Mathf.RoundToInt(Mathf.Lerp(sampleA.Pitch, sampleB.Pitch, t))`
  * `yaw = MeasurementTool.angleToByte(Mathf.LerpAngle(MeasurementTool.byteToAngle(sampleA.Yaw), MeasurementTool.byteToAngle(sampleB.Yaw), t))`
* За счёт интерполяции на сервере даже в режиме `0.25x` (слоу-мо) призраки движутся абсолютно плавно.

### 6.2. Перемотка (`Seek(float targetTime)`)
* **Вперёд (`targetTime > CurrentTime`):** применить только события состояния (`Equip`, `Dequip`, `StanceChanged`, `LeanChanged`, `ClothingChanged`, `ActorDied`, `ActorRevived`) в диапазоне `(CurrentTime, targetTime]`, игнорируя мгновенные эффекты (`GunShoot`, `GunProject`, `WorldEffect`).
* **Назад (`targetTime < CurrentTime`):** сбросить состояние каждого призрака на начальное (если призрак был убит — отправить `SendRevive` с позицией из `targetTime`), затем быстро прогнать события состояния от `0` до `targetTime`.

### 6.3. Управление зрителем (`ViewerController`)
* Перед началом реплея сохранить исходные `Position`, `Rotation` зрителя.
* Добавить `viewer.SteamID` в `HashSet<CSteamID> ActiveViewers`:
  * В `DamageTool.damagePlayerRequested`: если жертва или атакующий в `ActiveViewers` -> `shouldAllow = false`.
* Телепортировать зрителя на безопасную обзорную точку над сценой (`player.teleportToLocationUnsafe(focusPoint + Vector3.up * 5f, yaw)`), чтобы клиент подгрузил карту и не выгрузил модели призраков по дистанции.
* Подписаться на `Provider.onEnemyDisconnected`: если зритель вышел с сервера — немедленно остановить сессию, вернуть все `NetId` в `NetIdBlockPool` и удалить из `ActiveViewers`.
* При остановке реплея (`/replay stop` или конец клипа) — отправить `SendDespawnGhost` для всех призраков, вернуть зрителя на сохранённые координаты и убрать неуязвимость.

### 6.4. Killcam-режим
* `RingBufferRecorder` держит последние 15 секунд мира в циклическом буфере (`300` тиков при 20 Гц).
* При событии `PlayerLife.onPlayerDied`:
  1. Снять срез последних `10–12` секунд буфера, отфильтровав актёров в радиусе `150` метров от места смерти жертвы.
  2. Сохранить `ReplayClip` в словарь `Dictionary<CSteamID, ReplayClip>` с TTL 60 секунд.
  3. Уведомить жертву в чат о доступности команды `/killcam`.

---

## 7. Поэтапный план разработки (Milestones для локальной нейросети)

> **Рекомендация:** выдавайте локальной нейросети по **одному шагу за раз**, компилируйте и проверяйте в игре перед переходом к следующему.

### Шаг 1 — MVP «Одинокий Призрак» (проверка сетевого протокола)
**Задача:** реализовать `NetIdBlockPool`, `GhostActorNetHandle`, `NetMethodCache`, `ReplayPacketSender` и команду `/replay testghost`.
* При вводе `/replay testghost` перед игроком (на 5 м впереди) спавнится 1 призрак **только для вызвавшего игрока**.
* Призрак берёт в руки автомат (например, Maplestrike/Zubeknakov по GUID), идёт 10 метров в сторону за 3 секунды (`SendPlayerStates` на 20 Гц), делает 3 выстрела (`SendPlayShoot`), приседает (`SendStance`), падает в рэгдолл (`SendDead`) и через 3 секунды исчезает (`PlayerDisconnected`).
* **Критерий приёмки:** второй игрок рядом призрака не видит; у зрителя не зависает движение реальных игроков; при повторном вызове команды всё работает чисто без ошибок в логе клиента и сервера.

### Шаг 2 — Модели и запись в память
**Задача:** реализовать папку `Models/`, `ReplayCapturePatches.cs`, `RingBufferRecorder` и `ClipRecorderService`.
* Добавить команды `/replay start` и `/replay stop` (запись клипа в оперативную память, вывод в чат статистики: длительность, число актёров, тиков и событий).

### Шаг 3 — Воспроизведение и управление временем
**Задача:** реализовать `ReplaySession`, `ReplayPlaybackManager`, `ViewerController` и команды:
* `/replay play` — запуск последнего записанного клипа
* `/replay stop` — остановка и очистка призраков
* `/replay pause` — пауза / продолжение
* `/replay speed <0.25|0.5|1|2>` — изменение скорости
* `/replay seek <seconds>` — перемотка вперёд и назад

### Шаг 4 — Killcam и сохранение на диск (`.ureplay`)
**Задача:**
* Подключить `RingBufferRecorder` к `PlayerLife.onPlayerDied` и реализовать `/killcam`.
* Реализовать `ReplaySerializer` (`BinaryWriter`/`BinaryReader` поверх `GZipStream` с магическим заголовком `UREP` и номером версии формата).
* Добавить команды `/replay save <name>`, `/replay load <name>`, `/replay list`.

### Шаг 5 — Полировка и визуал
**Задача:**
* Добавить воспроизведение трассеров (`SendPlayProject`), смену одежды в процессе клипа, взрывы/эффекты (`EffectManager.triggerEffect` с `TriggerEffectParameters.SetRelevantPlayer(viewerConnection)`).
* Опционально: добавить простой UI-таймлайн (время, скорость, пауза) через `EffectManager.sendUIEffect`.

---

## 8. Чек-лист частых ошибок (приложить к каждому промпту для LLM)

1. **Никакого legacy API:** НЕ использовать `channel.send`, `ask...`, `tell...` — только `NetMessages.SendMessageToClient`, `ClientStaticMethod` и `ClientInstanceMethod`.
2. **Всегда синхронизировать `PlayerManager.seq`:** без инкремента приватного статического `PlayerManager.seq` клиент отбросит пакеты движения либо сломает отображение реальных игроков.
3. **Строго Main Thread Unity:** все обращения к `NetMessages`, `ClientInstanceMethod.Invoke`, `NetIdRegistry`, `Provider.clients`, `Transform.position` выполнять только в главном потоке (`await UniTask.SwitchToMainThread()`).
4. **Не перепутать `FakeSteamId` со зрителем:** `ghost.FakeSteamId != viewer.playerID.steamID` обязательно!
5. **Уникальный `byte ChannelId`:** не допускать пересечения с `SteamPlayer.channel` реальных игроков.
6. **Освобождение ресурсов:** при любом исключении, остановке реплея, выгрузке плагина (`DisposeAsync`) или выходе зрителя — гарантированно слать `PlayerDisconnected` (если зритель онлайн) и возвращать `NetId` в `NetIdBlockPool`.
7. **Проверка `ActiveUseableNetId`:** не отправлять `SendPlayShoot` / `SendPlayProject` / `SendPlayReload`, если у призрака сейчас нет экипированного оружия (`ActiveUseableNetId == NetId.INVALID`).
