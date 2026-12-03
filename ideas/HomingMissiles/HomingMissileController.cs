using System;
using Microsoft.Extensions.Logging;
using SDG.Unturned;
using Steamworks;
using UnityEngine;

namespace HomingMissiles
{
    public class HomingMissileController : MonoBehaviour
    {
        public Player Shooter { get; set; }
        public HomingMissilesConfiguration Config { get; set; }
        public Transform Target { get; set; }
        public Vector3 Velocity { get; set; }

        private Rigidbody m_Rb;
        private Vector3 m_LastKnownTargetPos;
        private float m_LifeTimeTimer;
        private float m_TrailTimer;
        private bool m_IsExploded;

        public void Initialize(Player shooter, HomingMissilesConfiguration config, Vector3 initialDirection)
        {
            Shooter = shooter;
            Config = config;
            Velocity = initialDirection.normalized * config.FlightSpeed;

            m_Rb = GetComponent<Rigidbody>();
            if (m_Rb != null)
            {
                m_Rb.useGravity = false;
                m_Rb.velocity = Velocity;
                m_Rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
            }

            // 1. Проверяем захваченную игроком цель (ПКМ прицеливание / Lock-on память)
            if (config.EnableLockOn && shooter != null)
            {
                Target = TargetLockManager.GetLockedTarget(shooter.channel.owner.playerID.steamID.m_SteamID);
            }

            // 2. Если цели нет — автопоиск (приоритет зомби/игроки)
            if (Target == null && (config.TargetMode.Equals("Hybrid", StringComparison.OrdinalIgnoreCase) || 
                                   config.TargetMode.Equals("AutoNearest", StringComparison.OrdinalIgnoreCase)))
            {
                Target = FindNearestTarget();
            }

            if (Target != null)
            {
                m_LastKnownTargetPos = GetTargetCenter(Target);
            }
        }

        private void FixedUpdate()
        {
            if (m_IsExploded) return;

            m_LifeTimeTimer += Time.fixedDeltaTime;
            if (m_LifeTimeTimer >= Config.LifeTime)
            {
                Explode();
                return;
            }

            // 1. Поиск / обновление координат цели
            if (Target != null && Target.gameObject.activeInHierarchy)
            {
                var zombie = Target.GetComponent<Zombie>();
                if (zombie != null && zombie.isDead)
                {
                    Target = null;
                }
                else
                {
                    m_LastKnownTargetPos = GetTargetCenter(Target);
                }
            }

            if (Target == null && (Config.TargetMode.Equals("Hybrid", StringComparison.OrdinalIgnoreCase) ||
                                  Config.TargetMode.Equals("AutoNearest", StringComparison.OrdinalIgnoreCase)))
            {
                Target = FindNearestTarget();
                if (Target != null)
                {
                    m_LastKnownTargetPos = GetTargetCenter(Target);
                }
            }

            // 2. Вектор наведения на цель и расстояние до неё
            Vector3 desiredDirection;
            float distToTarget = float.MaxValue;

            if (Target != null || m_LastKnownTargetPos != Vector3.zero)
            {
                Vector3 toTarget = m_LastKnownTargetPos - transform.position;
                distToTarget = toTarget.magnitude;
                desiredDirection = toTarget.normalized;
            }
            else
            {
                desiredDirection = transform.forward;
            }

            // 3. Обход препятствий (3D Raycast Whiskers)
            // ТЕРМИНАЛЬНЫЙ РЕЖИМ (Terminal Guidance):
            // Если ракета ближе 10 метров к цели — ПОЛНОСТЬЮ ОТКЛЮЧАЕМ уклонение от препятствий,
            // чтобы ракета не шарахалась от земли под ногами зомби, а пикировала прямо в цель!
            if (Config.EnableObstacleAvoidance && distToTarget > 10.0f)
            {
                Vector3 avoidanceDir = CalculateObstacleAvoidance(distToTarget);
                if (avoidanceDir != Vector3.zero)
                {
                    desiredDirection = (avoidanceDir * Config.AvoidanceWeight + desiredDirection).normalized;
                }
            }

            // В терминальной фазе (<15м) увеличиваем скорость доворота для точного поражения
            float currentTurnRate = (distToTarget <= 15.0f) ? (Config.TurnRate * 1.5f) : Config.TurnRate;

            // 4. Плавный доворот вектора скорости к цели
            Vector3 newVelocity = Vector3.RotateTowards(
                Velocity,
                desiredDirection * Config.FlightSpeed,
                currentTurnRate * Time.fixedDeltaTime,
                0f
            );

            Velocity = newVelocity.normalized * Config.FlightSpeed;
            transform.rotation = Quaternion.LookRotation(Velocity);

            if (m_Rb != null)
            {
                m_Rb.velocity = Velocity;
            }

            float stepDist = Velocity.magnitude * Time.fixedDeltaTime;

            // 5. Проверка коллизий перед перемещением
            int collisionMask = RayMasks.BLOCK_COLLISION | RayMasks.DAMAGE_SERVER | RayMasks.AGENT;
            if (Physics.Raycast(transform.position, Velocity.normalized, out RaycastHit hit, stepDist + 0.25f, collisionMask))
            {
                // Игнорируем стрелка в первые 0.25с полета
                if (m_LifeTimeTimer < 0.25f && Shooter != null && (hit.transform == Shooter.transform || hit.transform.IsChildOf(Shooter.transform)))
                {
                    transform.position += Velocity * Time.fixedDeltaTime;
                }
                else
                {
                    transform.position = hit.point;
                    Explode();
                    return;
                }
            }
            else
            {
                transform.position += Velocity * Time.fixedDeltaTime;
            }

            // 6. Спавн шлейфа / дыма для отображения полета
            m_TrailTimer += Time.fixedDeltaTime;
            if (m_TrailTimer >= Config.TrailInterval)
            {
                m_TrailTimer = 0f;
                TriggerTrail();
            }
        }

        private Vector3 CalculateObstacleAvoidance(float distToTarget)
        {
            int mask = RayMasks.BLOCK_COLLISION;
            Vector3 fwd = transform.forward;
            Vector3 up = transform.up;
            Vector3 right = transform.right;

            // Дистанция сканирования не должна превышать 75% дистанции до цели
            float probeDist = Mathf.Min(Config.SensorDistance, distToTarget * 0.75f);
            if (probeDist < 3.0f) return Vector3.zero;

            if (Physics.Raycast(transform.position, fwd, out RaycastHit centerHit, probeDist, mask))
            {
                // Если перед нами цель — не уклоняемся от неё
                if (Target != null && (centerHit.transform == Target || centerHit.transform.IsChildOf(Target)))
                {
                    return Vector3.zero;
                }

                float angleRad = Config.WhiskerAngle * Mathf.Deg2Rad;
                float tangent = Mathf.Tan(angleRad);

                Vector3[] probes = new Vector3[]
                {
                    (fwd + up * tangent).normalized,
                    (fwd - up * tangent).normalized,
                    (fwd + right * tangent).normalized,
                    (fwd - right * tangent).normalized,
                    (fwd + (up + right).normalized * tangent).normalized,
                    (fwd + (up - right).normalized * tangent).normalized,
                    (fwd + (-up + right).normalized * tangent).normalized,
                    (fwd + (-up - right).normalized * tangent).normalized
                };

                float bestDist = 0f;
                Vector3 bestDir = centerHit.normal;

                foreach (var probe in probes)
                {
                    if (!Physics.Raycast(transform.position, probe, out RaycastHit probeHit, probeDist, mask))
                    {
                        return probe;
                    }

                    if (probeHit.distance > bestDist)
                    {
                        bestDist = probeHit.distance;
                        bestDir = probe;
                    }
                }

                return bestDir;
            }

            return Vector3.zero;
        }

        /// <summary>
        /// Поиск ближайшей живой цели (зомби, игрок, транспорт)
        /// </summary>
        public Transform FindNearestTarget()
        {
            Transform best = null;
            float minDistance = Config.MaxTargetRange;
            ulong shooterId = Shooter != null ? Shooter.channel.owner.playerID.steamID.m_SteamID : 0;

            // 1. Поиск среди всех живых ЗОМБИ на карте
            if (ZombieManager.regions != null)
            {
                for (int r = 0; r < ZombieManager.regions.Length; r++)
                {
                    var region = ZombieManager.regions[r];
                    if (region?.zombies == null) continue;

                    for (int i = 0; i < region.zombies.Count; i++)
                    {
                        var z = region.zombies[i];
                        if (z == null || z.isDead) continue;

                        float dist = Vector3.Distance(transform.position, z.transform.position);
                        if (dist < minDistance)
                        {
                            minDistance = dist;
                            best = z.transform;
                        }
                    }
                }
            }

            // 2. Поиск среди других ИГРОКОВ
            if (Provider.clients != null)
            {
                for (int i = 0; i < Provider.clients.Count; i++)
                {
                    var client = Provider.clients[i];
                    if (client?.player == null || client.player.life == null || client.player.life.isDead) continue;
                    if (client.player.channel.owner.playerID.steamID.m_SteamID == shooterId) continue;

                    float dist = Vector3.Distance(transform.position, client.player.transform.position);
                    if (dist < minDistance)
                    {
                        minDistance = dist;
                        best = client.player.transform;
                    }
                }
            }

            // 3. Поиск среди ТЕХНИКИ
            if (VehicleManager.vehicles != null)
            {
                for (int i = 0; i < VehicleManager.vehicles.Count; i++)
                {
                    var vehicle = VehicleManager.vehicles[i];
                    if (vehicle == null || vehicle.isDead) continue;

                    float dist = Vector3.Distance(transform.position, vehicle.transform.position);
                    if (dist < minDistance)
                    {
                        minDistance = dist;
                        best = vehicle.transform;
                    }
                }
            }

            return best;
        }

        private Vector3 GetTargetCenter(Transform t)
        {
            if (t == null) return transform.position;

            var zombie = t.GetComponent<Zombie>() ?? DamageTool.getZombie(t);
            if (zombie != null)
            {
                return zombie.transform.position + Vector3.up * 1.0f;
            }

            var player = t.GetComponent<Player>() ?? DamageTool.getPlayer(t);
            if (player != null)
            {
                return player.transform.position + Vector3.up * 1.0f;
            }

            var vehicle = t.GetComponent<InteractableVehicle>() ?? DamageTool.getVehicle(t);
            if (vehicle != null)
            {
                return vehicle.transform.position + Vector3.up * 0.8f;
            }

            return t.position + Vector3.up * 0.5f;
        }

        private void TriggerTrail()
        {
            if (Config.TrailEffectId == 0) return;

            EffectAsset asset = Assets.FindEffectAssetByGuidOrLegacyId(Guid.Empty, Config.TrailEffectId);
            if (asset == null) return;

            TriggerEffectParameters parameters = new TriggerEffectParameters(asset);
            parameters.position = transform.position;
            parameters.relevantDistance = Config.TrailVisibleDistance;
            parameters.reliable = false;
            EffectManager.triggerEffect(parameters);
        }

        public void Explode()
        {
            if (m_IsExploded) return;
            m_IsExploded = true;

            try
            {
                CSteamID killerId = Shooter != null ? Shooter.channel.owner.playerID.steamID : CSteamID.Nil;

                ExplosionParameters parameters = new ExplosionParameters(
                    transform.position,
                    Config.ExplosionRadius,
                    EDeathCause.MISSILE,
                    killerId
                );

                parameters.playerDamage = Config.PlayerDamage;
                parameters.zombieDamage = Config.ZombieDamage;
                parameters.animalDamage = Config.ZombieDamage;
                parameters.vehicleDamage = Config.VehicleDamage;
                parameters.barricadeDamage = Config.BarricadeDamage;
                parameters.structureDamage = Config.StructureDamage;
                parameters.damageOrigin = EDamageOrigin.Rocket_Explosion;
                parameters.penetrateBuildables = true;
                parameters.launchSpeed = 25f;

                DamageTool.explode(parameters, out var kills);

                if (Shooter != null)
                {
                    foreach (var kill in kills)
                    {
                        Shooter.sendStat(kill);
                    }
                }

                if (Config.ExplosionEffectId != 0)
                {
                    EffectAsset expAsset = Assets.FindEffectAssetByGuidOrLegacyId(Guid.Empty, Config.ExplosionEffectId);
                    if (expAsset != null)
                    {
                        TriggerEffectParameters effectParams = new TriggerEffectParameters(expAsset);
                        effectParams.position = transform.position;
                        effectParams.relevantDistance = EffectManager.LARGE;
                        effectParams.reliable = true;
                        effectParams.wasInstigatedByPlayer = true;
                        EffectManager.triggerEffect(effectParams);
                    }
                }
            }
            catch (Exception ex)
            {
                HomingMissilesPlugin.Instance?.PluginLogger.LogError($"Error during missile explosion: {ex.Message}");
            }

            Destroy(gameObject);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (m_IsExploded || other.isTrigger) return;

            if (m_LifeTimeTimer < 0.25f && Shooter != null && (other.transform == Shooter.transform || other.transform.IsChildOf(Shooter.transform)))
            {
                return;
            }

            Explode();
        }
    }
}
