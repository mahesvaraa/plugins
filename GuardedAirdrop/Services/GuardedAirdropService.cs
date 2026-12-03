using System;
using System.Collections.Generic;
using GuardedAirdrop.Components;
using GuardedAirdrop.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using OpenMod.API.Ioc;
using OpenMod.API.Prioritization;
using SDG.Unturned;
using Steamworks;
using UnityEngine;

namespace GuardedAirdrop.Services
{
    [PluginServiceImplementation(Lifetime = ServiceLifetime.Singleton)]
    public class GuardedAirdropService : IGuardedAirdropService, IDisposable
    {
        private readonly ILogger<GuardedAirdropService> _logger;
        private readonly IStringLocalizer _stringLocalizer;
        private readonly IConfiguration _configuration;

        private GuardedAirdropConfig _config;
        private GuardedAirdropInstance _activeInstance;
        private GameObject _serviceRunner;
        private float _lastAutoStartTime;

        public bool IsEventActive => _activeInstance != null && _activeInstance.State != GuardedAirdropInstance.EEventState.Ended;

        public GuardedAirdropService(
            ILogger<GuardedAirdropService> logger,
            IStringLocalizer stringLocalizer,
            IConfiguration configuration)
        {
            _logger = logger;
            _stringLocalizer = stringLocalizer;
            _configuration = configuration;

            _config = _configuration.Get<GuardedAirdropConfig>() ?? new GuardedAirdropConfig();

            RegisterHooks();
            InitRunner();
        }

        private void InitRunner()
        {
            _serviceRunner = new GameObject("GuardedAirdropServiceRunner");
            UnityEngine.Object.DontDestroyOnLoad(_serviceRunner);
            var runner = _serviceRunner.AddComponent<GuardedAirdropRunner>();
            runner.Init(this);
        }

        public void UpdateLoop()
        {
            if (_config.AutoStartIntervalMinutes > 0 && !IsEventActive)
            {
                if (Time.time - _lastAutoStartTime >= _config.AutoStartIntervalMinutes * 60f)
                {
                    _lastAutoStartTime = Time.time;
                    StartGuardedAirdropEvent();
                }
            }
        }

        private void RegisterHooks()
        {
            BarricadeManager.onBarricadeSpawned += OnBarricadeSpawned;
            BarricadeManager.onDamageBarricadeRequested += OnDamageBarricadeRequested;
            BarricadeDrop.OnSalvageRequested_Global += OnSalvageBarricadeRequested;
        }

        private void UnregisterHooks()
        {
            BarricadeManager.onBarricadeSpawned -= OnBarricadeSpawned;
            BarricadeManager.onDamageBarricadeRequested -= OnDamageBarricadeRequested;
            BarricadeDrop.OnSalvageRequested_Global -= OnSalvageBarricadeRequested;
        }

        public bool StartGuardedAirdropEvent()
        {
            if (IsEventActive)
            {
                _logger.LogWarning("Guarded airdrop event is already active!");
                return false;
            }

            if (!FindRandomRoadPointInCity(out Vector3 targetRoadPoint, out string cityName))
            {
                _logger.LogWarning("Could not find suitable road point in any city for airdrop!");
                return false;
            }

            _logger.LogInformation($"Spawning Guarded Airdrop Plane to city '{cityName}' at {targetRoadPoint}");

            // Find airdrop cargo spawn table id
            ushort airdropTableId = 0;
            if (AirdropDevkitNodeSystem.Get() != null)
            {
                var nodes = AirdropDevkitNodeSystem.Get().GetAllNodes();
                if (nodes != null)
                {
                    foreach (var n in nodes)
                    {
                        if (n != null && n.id != 0)
                        {
                            airdropTableId = n.id;
                            break;
                        }
                    }
                }
            }

            if (airdropTableId == 0)
            {
                airdropTableId = 1; // Default fallback
            }

            LevelManager.airdrop(targetRoadPoint, airdropTableId, _config.PlaneSpeed);

            // Create event controller instance
            var go = new GameObject("GuardedAirdropInstance");
            _activeInstance = go.AddComponent<GuardedAirdropInstance>();
            _activeInstance.Initialize(targetRoadPoint, cityName, _config, BroadcastMessage, () =>
            {
                _activeInstance = null;
            });

            BroadcastMessage("airdrop_incoming", cityName);
            return true;
        }

        public void StopActiveEvent()
        {
            if (_activeInstance != null)
            {
                _activeInstance.CleanUp();
                _activeInstance = null;
            }
        }

        private void OnBarricadeSpawned(BarricadeRegion region, BarricadeDrop drop)
        {
            if (_activeInstance == null || _activeInstance.State != GuardedAirdropInstance.EEventState.PlaneIncoming) return;
            if (drop == null || drop.model == null) return;

            var storage = drop.interactable as InteractableStorage;
            if (storage != null && storage.items != null)
            {
                float dist = Vector3.Distance(drop.model.position, _activeInstance.TargetPosition);
                if (dist < 50f)
                {
                    _activeInstance.OnCrateSpawned(drop.model, storage);
                }
            }
        }

        private void OnDamageBarricadeRequested(CSteamID instigatorSteamID, Transform barricadeTransform, ref ushort pendingTotalDamage, ref bool shouldAllow, EDamageOrigin damageOrigin)
        {
            if (_activeInstance == null || _activeInstance.State == GuardedAirdropInstance.EEventState.Ended) return;

            // Check if damage is to our Horde Beacon
            if (_activeInstance.CurrentBeaconTransform != null && barricadeTransform == _activeInstance.CurrentBeaconTransform)
            {
                if (damageOrigin == EDamageOrigin.Horde_Beacon_Self_Destruct)
                {
                    _activeInstance.OnBeaconDestroyedByHorde();
                }
                return;
            }

            // Check if damage is to our Airdrop crate while it is locked
            if (_activeInstance.CrateTransform != null && barricadeTransform == _activeInstance.CrateTransform)
            {
                if (_activeInstance.State == GuardedAirdropInstance.EEventState.LandedLocked || _activeInstance.State == GuardedAirdropInstance.EEventState.PlaneIncoming)
                {
                    // Completely protect locked crate from player/explosive destruction
                    shouldAllow = false;
                    pendingTotalDamage = 0;
                }
            }
        }

        private void OnSalvageBarricadeRequested(BarricadeDrop drop, SteamPlayer salvager, ref bool shouldAllow)
        {
            if (_activeInstance == null || drop == null || drop.model == null) return;

            if (drop.model == _activeInstance.CrateTransform && _activeInstance.State == GuardedAirdropInstance.EEventState.LandedLocked)
            {
                shouldAllow = false;
            }
            else if (drop.model == _activeInstance.CurrentBeaconTransform)
            {
                shouldAllow = false;
            }
        }

        public void BroadcastMessage(string translationKey, params object[] args)
        {
            try
            {
                string formatted = _stringLocalizer[translationKey, args];
                if (string.IsNullOrEmpty(formatted) || formatted == translationKey)
                {
                    formatted = $"[Guarded Airdrop] {translationKey} " + string.Join(" ", args);
                }

                ChatManager.serverSendMessage(formatted, Color.white, null, null, EChatMode.GLOBAL, null, true);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error broadcasting chat message.");
            }
        }

        private bool FindRandomRoadPointInCity(out Vector3 targetPoint, out string cityName)
        {
            targetPoint = Vector3.zero;
            cityName = "Город";

            List<(Vector3 position, string name)> validLocations = new List<(Vector3, string)>();

            if (LocationDevkitNodeSystem.Get() != null)
            {
                var nodes = LocationDevkitNodeSystem.Get().GetAllNodes();
                if (nodes != null)
                {
                    foreach (var node in nodes)
                    {
                        if (node != null && !string.IsNullOrEmpty(node.locationName))
                        {
                            validLocations.Add((node.transform.position, node.locationName));
                        }
                    }
                }
            }

            if (validLocations.Count == 0 && LevelNodes.nodes != null)
            {
                for (int i = 0; i < LevelNodes.nodes.Count; i++)
                {
                    var node = LevelNodes.nodes[i];
                    if (node != null && node.type == ENodeType.LOCATION)
                    {
                        var locNode = node as LocationNode;
                        if (locNode != null && !string.IsNullOrEmpty(locNode.name))
                        {
                            validLocations.Add((locNode.point, locNode.name));
                        }
                    }
                }
            }

            if (validLocations.Count == 0)
            {
                return false;
            }

            // Shuffle and find a road within selected city
            validLocations.Sort((a, b) => UnityEngine.Random.value.CompareTo(0.5f));

            foreach (var loc in validLocations)
            {
                if (FindRoadNear(loc.position, 150f, out Vector3 roadPoint))
                {
                    targetPoint = roadPoint;
                    cityName = loc.name;
                    return true;
                }
            }

            // Fallback: pick the first city center with ground raycast
            var fallback = validLocations[0];
            cityName = fallback.name;
            targetPoint = fallback.position;
            if (Physics.Raycast(targetPoint + Vector3.up * 100f, Vector3.down, out RaycastHit hit, 200f, RayMasks.BLOCK_COLLISION))
            {
                targetPoint = hit.point;
            }
            return true;
        }

        private bool FindRoadNear(Vector3 center, float radius, out Vector3 foundRoadPoint)
        {
            foundRoadPoint = Vector3.zero;
            if (LevelRoads.roads == null || LevelRoads.roads.Count == 0) return false;

            float sqrRadius = radius * radius;
            List<Vector3> candidatePoints = new List<Vector3>();

            foreach (var road in LevelRoads.roads)
            {
                if (road == null || road.paths == null) continue;

                foreach (var path in road.paths)
                {
                    if (path == null || path.vertex == null) continue;

                    if ((path.vertex.position - center).sqrMagnitude <= sqrRadius)
                    {
                        candidatePoints.Add(path.vertex.position);
                    }
                }
            }

            if (candidatePoints.Count > 0)
            {
                Vector3 chosen = candidatePoints[UnityEngine.Random.Range(0, candidatePoints.Count)];
                if (Physics.Raycast(chosen + Vector3.up * 10f, Vector3.down, out RaycastHit hit, 25f, RayMasks.BLOCK_COLLISION))
                {
                    foundRoadPoint = hit.point;
                }
                else
                {
                    foundRoadPoint = chosen;
                }
                return true;
            }

            return false;
        }

        public void Dispose()
        {
            UnregisterHooks();
            StopActiveEvent();
            if (_serviceRunner != null)
            {
                UnityEngine.Object.Destroy(_serviceRunner);
            }
        }
    }

    public class GuardedAirdropRunner : MonoBehaviour
    {
        private GuardedAirdropService _service;

        public void Init(GuardedAirdropService service)
        {
            _service = service;
        }

        private void Update()
        {
            _service?.UpdateLoop();
        }
    }
}
