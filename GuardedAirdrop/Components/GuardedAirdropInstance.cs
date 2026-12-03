using System;
using System.Collections;
using System.Collections.Generic;
using GuardedAirdrop.Models;
using SDG.Unturned;
using Steamworks;
using UnityEngine;

namespace GuardedAirdrop.Components
{
    public class GuardedAirdropInstance : MonoBehaviour
    {
        public enum EEventState
        {
            PlaneIncoming,
            LandedLocked,
            UnlockedLooting,
            Ended
        }

        public EEventState State { get; private set; } = EEventState.PlaneIncoming;
        public Vector3 TargetPosition { get; private set; }
        public string CityName { get; private set; }
        public GuardedAirdropConfig Config { get; private set; }

        public Transform CrateTransform { get; private set; }
        public InteractableStorage CrateStorage { get; private set; }

        public Transform CurrentBeaconTransform { get; private set; }
        public InteractableBeacon CurrentBeaconInteractable { get; private set; }

        public int BeaconsRemaining { get; private set; }
        public float TimeRemaining { get; private set; }

        private System.Action<string, object[]> _broadcastAction;
        private System.Action _onFinishedAction;

        private float _lastBroadcastTime;
        private bool _isInitialized = false;

        public void Initialize(Vector3 targetPos, string cityName, GuardedAirdropConfig config, System.Action<string, object[]> broadcaster, System.Action onFinished)
        {
            TargetPosition = targetPos;
            CityName = cityName;
            Config = config;
            _broadcastAction = broadcaster;
            _onFinishedAction = onFinished;
            BeaconsRemaining = config.RequiredBeaconsCount;
            State = EEventState.PlaneIncoming;
            _isInitialized = true;
        }

        public void OnCrateSpawned(Transform crateTransform, InteractableStorage storage)
        {
            if (State != EEventState.PlaneIncoming) return;

            CrateTransform = crateTransform;
            CrateStorage = storage;

            // Remove default CarepackageDestroy component so it doesn't despawn automatically
            var vanillaDestroy = crateTransform.GetComponent<CarepackageDestroy>();
            if (vanillaDestroy != null)
            {
                Destroy(vanillaDestroy);
            }

            // Setup Custom Loot if enabled
            if (Config.UseCustomLoot && CrateStorage != null && CrateStorage.items != null)
            {
                PopulateCustomLoot();
            }

            State = EEventState.LandedLocked;
            TimeRemaining = Config.LockedDurationSeconds;
            _lastBroadcastTime = Time.time;

            _broadcastAction?.Invoke("airdrop_landed_locked", new object[] { CityName, BeaconsRemaining });

            SpawnNextBeacon();
        }

        private void PopulateCustomLoot()
        {
            try
            {
                CrateStorage.items.clear();
                int count = UnityEngine.Random.Range(Config.CustomLootMinItems, Config.CustomLootMaxItems + 1);
                int spawned = 0;

                for (int i = 0; i < count * 3 && spawned < count; i++)
                {
                    if (Config.CustomLootTable == null || Config.CustomLootTable.Count == 0) break;

                    var loot = Config.CustomLootTable[UnityEngine.Random.Range(0, Config.CustomLootTable.Count)];
                    if (UnityEngine.Random.value <= loot.Chance)
                    {
                        byte amount = (byte)UnityEngine.Random.Range(loot.MinAmount, loot.MaxAmount + 1);
                        Item item = new Item(loot.ItemId, amount, 100);
                        if (CrateStorage.items.tryAddItem(item))
                        {
                            spawned++;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                UnturnedLog.error($"[GuardedAirdrop] Error generating custom loot: {ex}");
            }
        }

        private void SpawnNextBeacon()
        {
            if (CurrentBeaconTransform != null)
            {
                DestroyBeacon();
            }

            Vector3 beaconPos = (CrateTransform != null) ? CrateTransform.position + new Vector3(1.5f, 0, 0) : TargetPosition;
            // Raycast down to ground
            if (Physics.Raycast(beaconPos + Vector3.up * 10f, Vector3.down, out RaycastHit hit, 20f, RayMasks.BLOCK_COLLISION))
            {
                beaconPos = hit.point;
            }

            ItemBarricadeAsset asset = Assets.find(EAssetType.ITEM, Config.BeaconItemId) as ItemBarricadeAsset;
            if (asset == null)
            {
                UnturnedLog.warn($"[GuardedAirdrop] Horde Beacon item asset {Config.BeaconItemId} not found!");
                return;
            }

            Transform spawned = BarricadeManager.dropBarricade(new Barricade(asset), null, beaconPos, 0f, 0f, 0f, 0, 0);
            if (spawned != null)
            {
                CurrentBeaconTransform = spawned;
                CurrentBeaconInteractable = spawned.GetComponent<InteractableBeacon>();
                if (CurrentBeaconInteractable != null)
                {
                    CurrentBeaconInteractable.init(0);
                }

                // Spawn Mega Zombies for challenge
                SpawnMegaZombies(beaconPos);
            }
        }

        private void SpawnMegaZombies(Vector3 center)
        {
            if (Config.MegaZombiesPerBeacon <= 0) return;

            byte navIndex;
            if (!LevelNavigation.tryGetBounds(center, out navIndex))
            {
                navIndex = 0;
            }

            for (int i = 0; i < Config.MegaZombiesPerBeacon; i++)
            {
                float angle = (360f / Config.MegaZombiesPerBeacon) * i * Mathf.Deg2Rad;
                Vector3 spawnOffset = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle)) * 8f;
                Vector3 spawnPos = center + spawnOffset;

                if (Physics.Raycast(spawnPos + Vector3.up * 10f, Vector3.down, out RaycastHit hit, 20f, RayMasks.BLOCK_COLLISION))
                {
                    spawnPos = hit.point;
                }

                ZombieManager.manager?.addZombie(navIndex, 0, (byte)EZombieSpeciality.MEGA, 0, 0, 0, 0, 0, 0, spawnPos, UnityEngine.Random.Range(0f, 360f), isDead: false);
            }
        }

        public void OnBeaconDestroyedByHorde()
        {
            if (State != EEventState.LandedLocked) return;

            BeaconsRemaining--;
            CurrentBeaconTransform = null;
            CurrentBeaconInteractable = null;

            if (BeaconsRemaining <= 0)
            {
                UnlockCrate();
            }
            else
            {
                _broadcastAction?.Invoke("airdrop_beacon_cleared", new object[] { BeaconsRemaining });
                SpawnNextBeacon();
            }
        }

        private void UnlockCrate()
        {
            DestroyBeacon();
            State = EEventState.UnlockedLooting;
            TimeRemaining = Config.LootDurationSeconds;
            _lastBroadcastTime = Time.time;

            _broadcastAction?.Invoke("airdrop_unlocked", new object[] { CityName, (int)TimeRemaining });
        }

        private void DestroyBeacon()
        {
            if (CurrentBeaconTransform != null)
            {
                var drop = BarricadeManager.FindBarricadeByRootTransform(CurrentBeaconTransform);
                if (drop != null && BarricadeManager.tryGetRegion(CurrentBeaconTransform, out byte x, out byte y, out ushort plant, out BarricadeRegion region))
                {
                    BarricadeManager.destroyBarricade(drop, x, y, plant);
                }
                CurrentBeaconTransform = null;
                CurrentBeaconInteractable = null;
            }
        }

        private void DestroyCrate()
        {
            if (CrateTransform != null)
            {
                var drop = BarricadeManager.FindBarricadeByRootTransform(CrateTransform);
                if (drop != null && BarricadeManager.tryGetRegion(CrateTransform, out byte x, out byte y, out ushort plant, out BarricadeRegion region))
                {
                    BarricadeManager.destroyBarricade(drop, x, y, plant);
                }
                CrateTransform = null;
                CrateStorage = null;
            }
        }

        private void Update()
        {
            if (!_isInitialized || State == EEventState.Ended) return;

            if (State == EEventState.LandedLocked)
            {
                TimeRemaining -= Time.deltaTime;

                if (TimeRemaining <= 0)
                {
                    UnlockCrate();
                    return;
                }

                if (Time.time - _lastBroadcastTime >= Config.TimerBroadcastIntervalSeconds)
                {
                    _lastBroadcastTime = Time.time;
                    _broadcastAction?.Invoke("airdrop_status_locked", new object[] { CityName, (int)TimeRemaining, BeaconsRemaining });
                }
            }
            else if (State == EEventState.UnlockedLooting)
            {
                TimeRemaining -= Time.deltaTime;

                if (TimeRemaining <= 0)
                {
                    ExpireEvent();
                    return;
                }

                if (Time.time - _lastBroadcastTime >= Config.TimerBroadcastIntervalSeconds)
                {
                    _lastBroadcastTime = Time.time;
                    _broadcastAction?.Invoke("airdrop_status_looting", new object[] { CityName, (int)TimeRemaining });
                }
            }
        }

        private void ExpireEvent()
        {
            _broadcastAction?.Invoke("airdrop_expired", new object[] { CityName });
            CleanUp();
        }

        public void CleanUp()
        {
            State = EEventState.Ended;
            DestroyBeacon();
            DestroyCrate();
            _onFinishedAction?.Invoke();
            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            DestroyBeacon();
        }
    }
}
