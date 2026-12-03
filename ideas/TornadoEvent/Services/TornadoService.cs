using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using TornadoEvent.Components;
using TornadoEvent.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using OpenMod.API.Ioc;
using SDG.Unturned;
using UnityEngine;

namespace TornadoEvent.Services
{
    [PluginServiceImplementation(Lifetime = ServiceLifetime.Singleton)]
    public class TornadoService : ITornadoService, IDisposable
    {
        private readonly ILogger<TornadoService> _logger;
        private readonly IStringLocalizer _stringLocalizer;
        private readonly IConfiguration _configuration;

        private TornadoConfig _config;
        private TornadoInstance _activeTornado;
        private GameObject _runnerObject;
        private float _lastAutoStartTime;

        public bool IsTornadoActive => _activeTornado != null;

        public TornadoService(
            ILogger<TornadoService> logger,
            IStringLocalizer stringLocalizer,
            IConfiguration configuration)
        {
            _logger = logger;
            _stringLocalizer = stringLocalizer;
            _configuration = configuration;

            _config = GetCurrentConfig();

            InitRunner();
        }

        public TornadoConfig GetCurrentConfig()
        {
            var config = _configuration.Get<TornadoConfig>() ?? new TornadoConfig();

            // Explicitly parse the "effects" section to support both simple lists (IDs or GUIDs) and structured objects
            var effectsSection = _configuration.GetSection("effects");
            var parsedEffects = new List<TornadoEffectEntry>();

            if (effectsSection.Exists())
            {
                foreach (var child in effectsSection.GetChildren())
                {
                    // Case 1: Plain number in list (e.g. "- 34" or "- 134")
                    if (ushort.TryParse(child.Value, out ushort singleId))
                    {
                        parsedEffects.Add(new TornadoEffectEntry
                        {
                            EffectId = singleId,
                            Weight = 10f,
                            MinScale = 1.0f,
                            MaxScale = 2.0f
                        });
                        continue;
                    }

                    // Case 2: Plain GUID string in list (e.g. "- 2c17fbd0f0ce49aeb3bc4637b68809a2")
                    if (!string.IsNullOrEmpty(child.Value) && Guid.TryParse(child.Value, out _))
                    {
                        parsedEffects.Add(new TornadoEffectEntry
                        {
                            EffectGuid = child.Value,
                            Weight = 10f,
                            MinScale = 1.0f,
                            MaxScale = 2.0f
                        });
                        continue;
                    }

                    // Case 3: Object binding (e.g. effectId: 34, weight: 50)
                    var entry = child.Get<TornadoEffectEntry>();
                    if (entry != null && (entry.EffectId > 0 || !string.IsNullOrEmpty(entry.EffectGuid)))
                    {
                        if (entry.Weight <= 0f) entry.Weight = 10f;
                        if (entry.MaxScale <= 0f) entry.MaxScale = 2f;
                        if (entry.MinScale <= 0f) entry.MinScale = 1f;
                        parsedEffects.Add(entry);
                        continue;
                    }

                    // Case 4: Manual property extraction fallback
                    string idStr = child["effectId"] ?? child["id"] ?? child["EffectId"];
                    string guidStr = child["effectGuid"] ?? child["guid"] ?? child["EffectGuid"];

                    ushort manualId = 0;
                    if (!string.IsNullOrEmpty(idStr))
                    {
                        ushort.TryParse(idStr, out manualId);
                    }

                    if (manualId > 0 || !string.IsNullOrEmpty(guidStr))
                    {
                        float.TryParse(child["weight"] ?? child["Weight"], out float w);
                        float.TryParse(child["minScale"] ?? child["MinScale"], out float minS);
                        float.TryParse(child["maxScale"] ?? child["MaxScale"], out float maxS);
                        bool.TryParse(child["groundOnly"] ?? child["GroundOnly"], out bool groundOnly);

                        parsedEffects.Add(new TornadoEffectEntry
                        {
                            EffectId = manualId,
                            EffectGuid = guidStr,
                            Weight = w > 0f ? w : 10f,
                            MinScale = minS > 0f ? minS : 1.0f,
                            MaxScale = maxS > 0f ? maxS : 2.0f,
                            GroundOnly = groundOnly
                        });
                    }
                }
            }

            if (parsedEffects.Count > 0)
            {
                config.Effects = parsedEffects;
            }
            else if (config.Effects == null || config.Effects.Count == 0)
            {
                config.Effects = TornadoConfig.GetDefaultEffects();
            }

            return config;
        }

        private void InitRunner()
        {
            _runnerObject = new GameObject("TornadoServiceRunner");
            UnityEngine.Object.DontDestroyOnLoad(_runnerObject);
            var runner = _runnerObject.AddComponent<TornadoServiceRunner>();
            runner.Init(this);
        }

        public void UpdateLoop()
        {
            if (_config.AutoStartIntervalMinutes > 0 && !IsTornadoActive)
            {
                if (Time.time - _lastAutoStartTime >= _config.AutoStartIntervalMinutes * 60f)
                {
                    _lastAutoStartTime = Time.time;
                    StartTornado();
                }
            }
        }

        public bool StartTornado(ushort? overrideEffectId = null, string overrideEffectGuid = null)
        {
            if (IsTornadoActive) return false;

            Vector3 spawnPos = FindRandomSpawnPosition();
            return StartTornadoAt(spawnPos, overrideEffectId, overrideEffectGuid);
        }

        public bool StartTornadoAt(Vector3 position, ushort? overrideEffectId = null, string overrideEffectGuid = null)
        {
            if (IsTornadoActive) return false;

            // Re-read current config in case the admin changed config.yaml
            _config = GetCurrentConfig();

            if (overrideEffectId.HasValue && overrideEffectId.Value > 0)
            {
                _config.Effects = new List<TornadoEffectEntry>
                {
                    new TornadoEffectEntry
                    {
                        EffectId = overrideEffectId.Value,
                        Weight = 100f,
                        MinScale = 1.0f,
                        MaxScale = 2.0f
                    }
                };
            }
            else if (!string.IsNullOrEmpty(overrideEffectGuid))
            {
                _config.Effects = new List<TornadoEffectEntry>
                {
                    new TornadoEffectEntry
                    {
                        EffectGuid = overrideEffectGuid,
                        Weight = 100f,
                        MinScale = 1.0f,
                        MaxScale = 2.0f
                    }
                };
            }

            var effectSummaries = _config.Effects.Select(e =>
                !string.IsNullOrEmpty(e.EffectGuid) ? $"GUID:{e.EffectGuid}(W:{e.Weight})" : $"ID:{e.EffectId}(W:{e.Weight})");
            _logger.LogInformation($"[TornadoEvent] Spawning tornado with effects: {string.Join(", ", effectSummaries)}");

            // Ensure Y is aligned to ground
            if (Physics.Raycast(position + Vector3.up * 80f, Vector3.down, out RaycastHit hit, 160f, RayMasks.BLOCK_COLLISION))
            {
                position.y = hit.point.y;
            }

            GameObject tornadoGo = new GameObject("TornadoInstance");
            tornadoGo.transform.position = position;

            _activeTornado = tornadoGo.AddComponent<TornadoInstance>();
            _activeTornado.Initialize(_config, () =>
            {
                _activeTornado = null;
                Broadcast("tornado_dissipated");
            });

            Broadcast("tornado_spawned");
            return true;
        }

        public bool StopTornado()
        {
            if (!IsTornadoActive) return false;

            _activeTornado.Dissipate();
            _activeTornado = null;
            return true;
        }

        private Vector3 FindRandomSpawnPosition()
        {
            // Pick a random online player as rough area or map center
            if (Provider.clients.Count > 0)
            {
                var randomClient = Provider.clients[UnityEngine.Random.Range(0, Provider.clients.Count)];
                if (randomClient?.player != null)
                {
                    Vector2 randomCircle = UnityEngine.Random.insideUnitCircle.normalized * UnityEngine.Random.Range(40f, 120f);
                    return randomClient.player.transform.position + new Vector3(randomCircle.x, 0, randomCircle.y);
                }
            }

            // Fallback to (0, 50, 0)
            return new Vector3(0f, 50f, 0f);
        }

        private void Broadcast(string translationKey)
        {
            string message = _stringLocalizer[translationKey];
            if (string.IsNullOrEmpty(message)) return;

            if (Thread.CurrentThread.IsGameThread())
            {
                ChatManager.serverSendMessage(message, Color.white, null, null, EChatMode.GLOBAL, null, true);
            }
            else
            {
                UniTask.Post(() =>
                {
                    ChatManager.serverSendMessage(message, Color.white, null, null, EChatMode.GLOBAL, null, true);
                });
            }
        }

        public void Dispose()
        {
            StopTornado();
            if (_runnerObject != null)
            {
                UnityEngine.Object.Destroy(_runnerObject);
            }
        }
    }

    public class TornadoServiceRunner : MonoBehaviour
    {
        private TornadoService _service;

        public void Init(TornadoService service)
        {
            _service = service;
        }

        private void Update()
        {
            _service?.UpdateLoop();
        }
    }
}
