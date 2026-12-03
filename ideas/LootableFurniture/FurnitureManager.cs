using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using SDG.Unturned;
using Steamworks;
using UnityEngine;

namespace LootableFurniture
{
    public struct FurnitureKey : IEquatable<FurnitureKey>
    {
        public byte X { get; }
        public byte Y { get; }
        public ushort Index { get; }

        public FurnitureKey(byte x, byte y, ushort index)
        {
            X = x;
            Y = y;
            Index = index;
        }

        public bool Equals(FurnitureKey other) => X == other.X && Y == other.Y && Index == other.Index;
        public override bool Equals(object obj) => obj is FurnitureKey other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(X, Y, Index);
    }

    public class FurnitureInstance
    {
        public FurnitureKey Key { get; set; }
        public FurnitureProfileConfig Profile { get; set; }
        public bool IsLocked { get; set; } = true;
        public Items Storage { get; set; }
        public DateTime UnlockedAt { get; set; }
        public DateTime NextResetTime { get; set; }
        public Transform Transform { get; set; }
    }

    public class FurnitureSession
    {
        public CSteamID SteamId { get; set; }
        public Player Player { get; set; }
        public FurnitureInstance Instance { get; set; }
        public Vector3 Position { get; set; }
    }

    public class FurnitureManager : MonoBehaviour
    {
        public static FurnitureManager Instance { get; private set; }

        private readonly Dictionary<FurnitureKey, FurnitureInstance> m_Instances = new Dictionary<FurnitureKey, FurnitureInstance>();
        private readonly ConcurrentDictionary<CSteamID, FurnitureSession> m_ActiveSessions = new ConcurrentDictionary<CSteamID, FurnitureSession>();

        public static void Initialize()
        {
            if (Instance != null)
                return;

            var go = new GameObject("LootableFurnitureManager");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<FurnitureManager>();
        }

        private void Awake()
        {
            Instance = this;
            StartCoroutine(UpdateLoopCoroutine());
        }

        private void OnDestroy()
        {
            StopAllCoroutines();
            if (Instance == this)
                Instance = null;
        }

        public void RegisterSession(Player player, FurnitureInstance instance)
        {
            if (player == null || player.channel == null || instance == null)
                return;

            var steamId = player.channel.owner.playerID.steamID;
            m_ActiveSessions[steamId] = new FurnitureSession
            {
                SteamId = steamId,
                Player = player,
                Instance = instance,
                Position = instance.Transform != null ? instance.Transform.position : player.transform.position
            };
        }

        public void CloseSession(Player player)
        {
            if (player == null || player.channel == null)
                return;

            m_ActiveSessions.TryRemove(player.channel.owner.playerID.steamID, out _);
        }

        public FurnitureProfileConfig FindProfile(LevelObject levelObj)
        {
            if (levelObj == null || levelObj.asset == null)
                return null;

            var config = LootableFurniturePlugin.Instance?.PluginConfig;
            if (config == null || config.Profiles == null)
                return null;

            ushort assetId = levelObj.asset.id;
            string assetName = levelObj.asset.name ?? string.Empty;

            foreach (var profile in config.Profiles)
            {
                if (profile.AssetIds != null && profile.AssetIds.Contains(assetId))
                    return profile;

                if (profile.NameKeywords != null && profile.NameKeywords.Count > 0)
                {
                    foreach (var kw in profile.NameKeywords)
                    {
                        if (!string.IsNullOrEmpty(kw) && assetName.IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            return profile;
                        }
                    }
                }
            }

            return null;
        }

        public FurnitureInstance GetOrCreateInstance(byte x, byte y, ushort index, LevelObject levelObj, FurnitureProfileConfig profile)
        {
            var key = new FurnitureKey(x, y, index);
            if (!m_Instances.TryGetValue(key, out var instance))
            {
                instance = new FurnitureInstance
                {
                    Key = key,
                    Profile = profile,
                    IsLocked = true,
                    Transform = levelObj.transform,
                    Storage = null
                };
                m_Instances[key] = instance;
            }
            return instance;
        }

        public bool TryInteract(Player player, byte x, byte y, ushort index, LevelObject levelObj, bool requestedUsedState)
        {
            var config = LootableFurniturePlugin.Instance?.PluginConfig;
            if (config == null)
                return true;

            var profile = FindProfile(levelObj);
            if (profile == null)
            {
                // Не является лутаемой мебелью - ванильное поведение
                return true;
            }

            var instance = GetOrCreateInstance(x, y, index, levelObj, profile);

            // Если шкаф уже открыт и взломан:
            if (!instance.IsLocked)
            {
                if (instance.Storage != null)
                {
                    OpenFurnitureStorage(player, instance);
                }
                else
                {
                    SendMessage(player, config.MessageAlreadyLooted);
                }
                return false;
            }

            // Шкаф заперт! Проверяем отмычку
            bool hasLockpick = CheckLockpick(player, config, out bool isEquippedInHands);

            if (!hasLockpick || (config.RequireLockpickInHands && !isEquippedInHands))
            {
                SendMessage(player, config.MessageLocked);
                PlayRattleEffect(levelObj.transform.position);
                return false;
            }

            // Шанс поломки отмычки
            bool isBroken = UnityEngine.Random.value <= config.LockpickBreakChance;

            if (isBroken)
            {
                ConsumeLockpick(player, isEquippedInHands, fullyDestroy: true);
                SendMessage(player, config.MessageUnlockFail);
                PlayBreakEffect(levelObj.transform.position);
                return false;
            }

            // Успешный взлом
            if (config.ConsumeLockpickOnSuccess)
            {
                ConsumeLockpick(player, isEquippedInHands, fullyDestroy: true);
            }
            else if (config.DurabilityLossOnUse > 0)
            {
                ApplyDurabilityLoss(player, isEquippedInHands, config.DurabilityLossOnUse);
            }

            // Анимация и звук
            if (player.animator != null && player.animator.checkExists("Use"))
            {
                player.animator.play("Use", false);
            }
            PlaySuccessEffect(levelObj.transform.position);

            // Разблокируем
            instance.IsLocked = false;
            instance.UnlockedAt = DateTime.UtcNow;
            float respawnTime = profile.RespawnSeconds > 0 ? profile.RespawnSeconds : config.DefaultRespawnSeconds;
            instance.NextResetTime = DateTime.UtcNow.AddSeconds(respawnTime);

            // Генерируем лут
            instance.Storage = GenerateLootStorage(profile);

            // Распахиваем дверцу для всех клиентов
            ObjectManager.forceObjectBinaryState(levelObj.transform, true);

            // Нативно открываем инвентарь игроку (isStorageTrunk = false)
            OpenFurnitureStorage(player, instance);

            SendMessage(player, config.MessageUnlockSuccess);
            return false;
        }

        public void OpenFurnitureStorage(Player player, FurnitureInstance instance)
        {
            if (player == null || player.life.isDead || instance == null)
                return;

            if (instance.Storage == null)
            {
                instance.Storage = GenerateLootStorage(instance.Profile);
            }

            // Если у игрока уже открыто какое-то хранилище, закрываем его
            if (player.inventory.isStoring)
            {
                player.inventory.closeStorage();
            }

            // ВАЖНО: isStorageTrunk = false, чтобы Unturned на клиенте открыл окно Storage Dashboard!
            player.inventory.isStoring = true;
            player.inventory.isStorageTrunk = false;
            player.inventory.storage = null;
            player.inventory.updateItems(PlayerInventory.STORAGE, instance.Storage);
            player.inventory.sendStorage();

            RegisterSession(player, instance);
        }

        private bool CheckLockpick(Player player, FurniturePluginConfiguration config, out bool isEquippedInHands)
        {
            isEquippedInHands = false;

            if (player == null || player.equipment == null)
                return false;

            if (player.equipment.asset != null && config.LockpickItemIds.Contains(player.equipment.itemID))
            {
                isEquippedInHands = true;
                return true;
            }

            if (config.RequireLockpickInHands)
            {
                return false;
            }

            var search = new List<InventorySearch>();
            foreach (var lockpickId in config.LockpickItemIds)
            {
                search.Clear();
                player.inventory.search(search, lockpickId, false, true);
                if (search.Count > 0)
                {
                    return true;
                }
            }

            return false;
        }

        private void ConsumeLockpick(Player player, bool isEquippedInHands, bool fullyDestroy)
        {
            if (isEquippedInHands)
            {
                player.equipment.useStepA();
                player.equipment.useStepB();
            }
            else
            {
                var config = LootableFurniturePlugin.Instance?.PluginConfig;
                if (config == null) return;

                var search = new List<InventorySearch>();
                foreach (var lockpickId in config.LockpickItemIds)
                {
                    search.Clear();
                    player.inventory.search(search, lockpickId, false, true);
                    if (search.Count > 0)
                    {
                        var found = search[0];
                        player.inventory.removeItem(found.page, player.inventory.getIndex(found.page, found.jar.x, found.jar.y));
                        break;
                    }
                }
            }
        }

        private void ApplyDurabilityLoss(Player player, bool isEquippedInHands, byte loss)
        {
            if (isEquippedInHands)
            {
                byte currentQuality = player.equipment.quality;
                if (currentQuality <= loss)
                {
                    player.equipment.useStepA();
                    player.equipment.useStepB();
                }
                else
                {
                    player.equipment.quality = (byte)(currentQuality - loss);
                    player.equipment.sendUpdateQuality();
                }
            }
        }

        private Items GenerateLootStorage(FurnitureProfileConfig profile)
        {
            Items items = new Items(PlayerInventory.STORAGE);
            items.resize(profile.StorageWidth, profile.StorageHeight);

            if (profile.LootTable == null || profile.LootTable.Count == 0)
                return items;

            int targetCount = UnityEngine.Random.Range(profile.MinLootCount, profile.MaxLootCount + 1);
            var candidates = profile.LootTable.OrderBy(_ => UnityEngine.Random.value).ToList();

            int added = 0;
            foreach (var loot in candidates)
            {
                if (added >= targetCount)
                    break;

                if (UnityEngine.Random.value <= loot.Chance)
                {
                    byte amount = (byte)UnityEngine.Random.Range((int)loot.MinAmount, (int)loot.MaxAmount + 1);
                    byte quality = (byte)UnityEngine.Random.Range((int)loot.MinQuality, (int)loot.MaxQuality + 1);

                    Item item = new Item(loot.ItemId, amount, quality);
                    if (items.tryAddItem(item))
                    {
                        added++;
                    }
                }
            }

            return items;
        }

        private IEnumerator UpdateLoopCoroutine()
        {
            var wait = new WaitForSeconds(0.5f);
            int tickCounter = 0;

            while (true)
            {
                yield return wait;
                tickCounter++;

                // 1. Проверка дистанции для открытых хранилищ (каждые 0.5с)
                if (!m_ActiveSessions.IsEmpty)
                {
                    var closedSessions = new List<CSteamID>();
                    foreach (var kvp in m_ActiveSessions)
                    {
                        var session = kvp.Value;
                        if (session.Player == null || session.Player.life.isDead || (session.Player.transform.position - session.Position).sqrMagnitude > 36f)
                        {
                            if (session.Player != null && session.Player.inventory.isStoring)
                            {
                                session.Player.inventory.closeStorageAndNotifyClient();
                            }
                            closedSessions.Add(kvp.Key);
                        }
                    }

                    foreach (var steamId in closedSessions)
                    {
                        m_ActiveSessions.TryRemove(steamId, out _);
                    }
                }

                // 2. Проверка таймеров сброса мебели (каждые ~5 секунд)
                if (tickCounter % 10 == 0 && m_Instances.Count > 0)
                {
                    DateTime now = DateTime.UtcNow;
                    var keysToReset = new List<FurnitureKey>();

                    foreach (var kvp in m_Instances)
                    {
                        var inst = kvp.Value;
                        if (!inst.IsLocked && now >= inst.NextResetTime)
                        {
                            keysToReset.Add(kvp.Key);
                        }
                    }

                    foreach (var key in keysToReset)
                    {
                        if (m_Instances.TryGetValue(key, out var inst))
                        {
                            // Принудительно закрываем дверцу шкафа на клиентах
                            if (inst.Transform != null)
                            {
                                ObjectManager.forceObjectBinaryState(inst.Transform, false);
                            }

                            // Запираем и сбрасываем лут
                            inst.IsLocked = true;
                            inst.Storage = null;
                        }
                    }
                }
            }
        }

        private void SendMessage(Player player, string message)
        {
            if (player == null || string.IsNullOrWhiteSpace(message))
                return;

            ChatManager.serverSendMessage(message, Color.yellow, toPlayer: player.channel.owner, useRichTextFormatting: true);
        }

        private void PlayRattleEffect(Vector3 position)
        {
            AlertTool.alert(position, 4f);
        }

        private void PlayBreakEffect(Vector3 position)
        {
            AlertTool.alert(position, 8f);
        }

        private void PlaySuccessEffect(Vector3 position)
        {
            AlertTool.alert(position, 6f);
        }
    }
}
