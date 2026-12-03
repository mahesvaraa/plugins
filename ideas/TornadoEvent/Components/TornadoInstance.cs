using System;
using System.Collections.Generic;
using TornadoEvent.Models;
using SDG.Unturned;
using Steamworks;
using UnityEngine;

namespace TornadoEvent.Components
{
    public class TornadoInstance : MonoBehaviour
    {
        private struct CachedEffect
        {
            public EffectAsset Asset;
            public TornadoEffectEntry Entry;
        }

        private TornadoConfig _config;
        private System.Action _onDissipated;
        private readonly List<CachedEffect> _cachedEffects = new List<CachedEffect>();
        private float _totalWeight;

        private float _spawnTime;
        private float _lastParticleTime;
        private float _lastDamageTime;
        private float _lastImpulseTime;
        private float _moveAngle;
        private float _rotationAngle;

        private static readonly Collider[] OverlapBuffer = new Collider[64];
        private readonly HashSet<CSteamID> _affectedPlayers = new HashSet<CSteamID>();
        private readonly HashSet<InteractableVehicle> _affectedVehicles = new HashSet<InteractableVehicle>();

        public void Initialize(TornadoConfig config, System.Action onDissipated)
        {
            _config = config;
            _onDissipated = onDissipated;
            _spawnTime = Time.time;
            _moveAngle = UnityEngine.Random.Range(0f, 360f);

            _cachedEffects.Clear();
            _totalWeight = 0f;

            if (_config.Effects != null && _config.Effects.Count > 0)
            {
                foreach (var entry in _config.Effects)
                {
                    if (entry == null || entry.Weight <= 0f) continue;

                    EffectAsset asset = null;
                    if (!string.IsNullOrEmpty(entry.EffectGuid) && Guid.TryParse(entry.EffectGuid, out Guid parsedGuid))
                    {
                        asset = Assets.find<EffectAsset>(parsedGuid);
                    }
                    else if (entry.EffectId > 0)
                    {
                        asset = Assets.find(EAssetType.EFFECT, entry.EffectId) as EffectAsset;
                    }

                    if (asset != null)
                    {
                        _cachedEffects.Add(new CachedEffect
                        {
                            Asset = asset,
                            Entry = entry
                        });
                        _totalWeight += entry.Weight;
                    }
                    else
                    {
                        string target = !string.IsNullOrEmpty(entry.EffectGuid) ? $"GUID {entry.EffectGuid}" : $"ID {entry.EffectId}";
                        UnturnedLog.warn($"[TornadoEvent] Effect {target} was NOT found in game assets! (Check if ID is correct)");
                    }
                }
            }

            // Fallback to smoke if no valid effects found
            if (_cachedEffects.Count == 0)
            {
                var fallbackAsset = Assets.find(EAssetType.EFFECT, 34) as EffectAsset;
                if (fallbackAsset != null)
                {
                    var fallbackEntry = new TornadoEffectEntry { EffectId = 34, Weight = 1f, MinScale = 1.2f, MaxScale = 2.5f };
                    _cachedEffects.Add(new CachedEffect { Asset = fallbackAsset, Entry = fallbackEntry });
                    _totalWeight = 1f;
                }
            }
        }

        private void Update()
        {
            if (_config == null) return;

            // Check lifespan
            if (Time.time - _spawnTime >= _config.DurationSeconds)
            {
                Dissipate();
                return;
            }

            MoveTornado();
            SpawnSpiralParticles();
            ProcessNearbyEntities();
        }

        private void MoveTornado()
        {
            // Gently wander movement angle
            _moveAngle += UnityEngine.Random.Range(-25f, 25f) * Time.deltaTime;
            Vector3 moveDirection = new Vector3(Mathf.Cos(_moveAngle * Mathf.Deg2Rad), 0, Mathf.Sin(_moveAngle * Mathf.Deg2Rad));
            Vector3 targetPos = transform.position + moveDirection * (_config.MoveSpeed * Time.deltaTime);

            // Raycast down to adjust to terrain height
            if (Physics.Raycast(targetPos + Vector3.up * 80f, Vector3.down, out RaycastHit hit, 160f, RayMasks.BLOCK_COLLISION))
            {
                targetPos.y = hit.point.y;
            }

            transform.position = targetPos;
        }

        private void SpawnSpiralParticles()
        {
            if (_cachedEffects.Count == 0 || _config.ParticleSpawnRateHz <= 0.01f) return;

            float interval = 1f / _config.ParticleSpawnRateHz;
            if (Time.time - _lastParticleTime < interval) return;
            _lastParticleTime = Time.time;

            _rotationAngle = (_rotationAngle + 45f) % 360f;

            for (int i = 0; i < _config.ParticlesPerTick; i++)
            {
                CachedEffect selected = SelectRandomEffect();
                if (selected.Asset == null) continue;

                float hRatio;
                if (selected.Entry.GroundOnly)
                {
                    hRatio = UnityEngine.Random.Range(0f, 0.15f);
                }
                else
                {
                    hRatio = (float)i / Mathf.Max(1, _config.ParticlesPerTick) + UnityEngine.Random.Range(0f, 0.3f);
                    hRatio = Mathf.Clamp01(hRatio);
                }

                float currentHeight = hRatio * _config.Height;
                // Cone radius: wider at the top, narrower near the ground
                float currentRadius = Mathf.Lerp(1.5f, _config.Radius * 0.65f, hRatio);

                // Add slight chaotic jitter
                currentRadius += UnityEngine.Random.Range(-0.8f, 0.8f);

                float angle = _rotationAngle + (currentHeight * 12f) + (i * (360f / _config.ParticlesPerTick));
                float rad = angle * Mathf.Deg2Rad;

                Vector3 particlePos = transform.position + new Vector3(
                    Mathf.Cos(rad) * currentRadius,
                    currentHeight,
                    Mathf.Sin(rad) * currentRadius
                );

                float scaleMultiplier = UnityEngine.Random.Range(selected.Entry.MinScale, selected.Entry.MaxScale);
                scaleMultiplier *= (1.0f + hRatio * 0.4f);

                TriggerEffectParameters effectParams = new TriggerEffectParameters(selected.Asset)
                {
                    position = particlePos,
                    scale = Vector3.one * scaleMultiplier,
                    reliable = false,
                    relevantDistance = 128f
                };

                EffectManager.triggerEffect(effectParams);
            }
        }

        private CachedEffect SelectRandomEffect()
        {
            if (_cachedEffects.Count == 1) return _cachedEffects[0];

            float roll = UnityEngine.Random.Range(0f, _totalWeight);
            float current = 0f;

            foreach (var item in _cachedEffects)
            {
                current += item.Entry.Weight;
                if (roll <= current)
                {
                    return item;
                }
            }

            return _cachedEffects[0];
        }

        private void ProcessNearbyEntities()
        {
            int mask = RayMasks.PLAYER | RayMasks.ENEMY | RayMasks.VEHICLE | RayMasks.AGENT;
            int count = Physics.OverlapSphereNonAlloc(transform.position, _config.Radius, OverlapBuffer, mask);

            bool isDamageTick = Time.time - _lastDamageTime >= 0.5f;
            if (isDamageTick) _lastDamageTime = Time.time;

            bool isImpulseTick = Time.time - _lastImpulseTime >= 0.35f;
            if (isImpulseTick) _lastImpulseTime = Time.time;

            _affectedPlayers.Clear();
            _affectedVehicles.Clear();

            for (int i = 0; i < count; i++)
            {
                Collider col = OverlapBuffer[i];
                if (col == null) continue;

                // 1. Process Vehicles
                if (_config.ThrowVehicles)
                {
                    InteractableVehicle vehicle = DamageTool.getVehicle(col.transform);
                    if (vehicle != null && _affectedVehicles.Add(vehicle))
                    {
                        ApplyVehicleForces(vehicle);
                        continue;
                    }
                }

                // 2. Process Players
                Player player = DamageTool.getPlayer(col.transform);
                if (player != null && player.life.IsAlive && _affectedPlayers.Add(player.channel.owner.playerID.steamID))
                {
                    ApplyPlayerForcesAndDamage(player, isDamageTick, isImpulseTick);
                    continue;
                }

                // 3. Process Zombies
                Zombie zombie = col.GetComponentInParent<Zombie>();
                if (zombie != null && isDamageTick)
                {
                    Vector3 toCenter = (transform.position - zombie.transform.position).normalized;
                    DamageZombieParameters zombieParams = new DamageZombieParameters(zombie, toCenter, _config.DamagePerSecond * 0.5f);
                    DamageTool.damageZombie(zombieParams, out _, out _);
                }
            }

            // Reset speed multiplier for players who escaped
            ResetEscapedPlayers();
        }

        private void ApplyVehicleForces(InteractableVehicle vehicle)
        {
            Rigidbody rb = vehicle.GetComponent<Rigidbody>();
            if (rb == null || rb.isKinematic) return;

            Vector3 toCenter = (transform.position - vehicle.transform.position);
            float dist = toCenter.magnitude;
            if (dist < 0.1f) return;

            float pullFactor = Mathf.Clamp01(1f - (dist / _config.Radius));
            Vector3 pullDir = toCenter.normalized;
            Vector3 tangent = Vector3.Cross(Vector3.up, pullDir).normalized;

            Vector3 force = (pullDir * _config.PullStrength + tangent * (_config.PullStrength * 0.8f) + Vector3.up * _config.UpwardForce) * (pullFactor * 1.5f);
            rb.AddForce(force, ForceMode.Acceleration);
        }

        private void ApplyPlayerForcesAndDamage(Player player, bool isDamageTick, bool isImpulseTick)
        {
            Vector3 toCenter = transform.position - player.transform.position;
            float dist = toCenter.magnitude;
            float factor = Mathf.Clamp01(1f - (dist / _config.Radius));

            // Slow down player trying to fight against tornado wind
            float speedMult = Mathf.Clamp(1f - (factor * 0.7f), 0.2f, 1f);
            player.movement.sendPluginSpeedMultiplier(speedMult);

            // Apply periodic impulse inwards via explosion physics behind the player
            if (isImpulseTick && dist > 2.5f)
            {
                Vector3 pullDir = toCenter.normalized;
                Vector3 impulseCenter = player.transform.position - (pullDir * 3.5f) + (Vector3.down * 0.5f);

                ExplosionParameters explosion = new ExplosionParameters(
                    impulseCenter,
                    damageRadius: 7f,
                    cause: EDeathCause.SHRED,
                    killer: CSteamID.Nil
                )
                {
                    playerDamage = 0f,
                    zombieDamage = 0f,
                    animalDamage = 0f,
                    barricadeDamage = 0f,
                    structureDamage = 0f,
                    vehicleDamage = 0f,
                    resourceDamage = 0f,
                    objectDamage = 0f,
                    launchSpeed = _config.PullStrength * factor * 1.8f,
                    playImpactEffect = false
                };

                DamageTool.explode(explosion, out _);
            }

            // Inside eye of the vortex: deal damage
            if (isDamageTick && dist < 8f)
            {
                byte dmg = (byte)Mathf.Clamp(_config.DamagePerSecond * 0.5f, 1f, 100f);
                player.life.askDamage(dmg, Vector3.up, EDeathCause.SHRED, ELimb.SPINE, CSteamID.Nil, out _);

                if (_config.CauseBleedingAndFractures)
                {
                    if (UnityEngine.Random.value < 0.15f) player.life.serverSetBleeding(true);
                    if (UnityEngine.Random.value < 0.10f) player.life.serverSetLegsBroken(true);
                }
            }
        }

        private void ResetEscapedPlayers()
        {
            foreach (SteamPlayer client in Provider.clients)
            {
                if (client?.player == null) continue;
                if (!_affectedPlayers.Contains(client.playerID.steamID))
                {
                    if (Mathf.Abs(client.player.movement.pluginSpeedMultiplier - 1f) > 0.05f)
                    {
                        client.player.movement.sendPluginSpeedMultiplier(1f);
                    }
                }
            }
        }

        public void Dissipate()
        {
            // Restore speed for all players
            foreach (SteamPlayer client in Provider.clients)
            {
                if (client?.player?.movement != null)
                {
                    client.player.movement.sendPluginSpeedMultiplier(1f);
                }
            }

            _onDissipated?.Invoke();
            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            ResetEscapedPlayers();
        }
    }
}
