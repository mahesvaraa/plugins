using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SDG.Unturned;
using SDG.NetTransport;
using UnityEngine;
using OpenMod.API.Ioc;
using OpenMod.API.Users;
using OpenMod.Unturned.Users;
using OpenMod.API.Permissions;
using OpenMod.Core.Permissions;
using System.Reflection;
using OpenMod.API.Plugins;
using AirStrike.API;

using Microsoft.Extensions.Localization;

namespace AirStrike.Services
{
    [PluginServiceImplementation(Lifetime = ServiceLifetime.Singleton)]
    public class AirstrikeService : IAirstrikeService
    {
        private readonly ILogger<AirstrikeService> m_Logger;
        private readonly IUnturnedUserDirectory m_UserDirectory;
        private readonly IPermissionChecker m_PermissionChecker;
        private readonly AirStrikePlugin m_Plugin;
        private readonly IStringLocalizer m_Localizer;
        
        // Tracking cooldowns per player (SteamID -> LastUseTime)
        private readonly Dictionary<ulong, float> m_Cooldowns = new Dictionary<ulong, float>();

        // Helper component for managing rocket lifecycle, physics and explosions
        private class RocketController : MonoBehaviour
        {
            public int RocketIndex;
            public Microsoft.Extensions.Logging.ILogger Logger;
            public SteamPlayer Caller;
            public ItemGunAsset RpgAsset;
            public bool Exploded;
            public Vector3 Velocity;
            public float LifeTime = 15f;

            private void FixedUpdate()
            {
                if (Exploded) return;

                // Add gravity for a natural "falling path"
                Velocity += Physics.gravity * Time.fixedDeltaTime;

                float step = Velocity.magnitude * Time.fixedDeltaTime;
                
                // Raycast ahead to detect collision more reliably than triggers
                if (Physics.Raycast(transform.position, Velocity.normalized, out RaycastHit hit, step + 0.1f, RayMasks.BLOCK_COLLISION))
                {
                    transform.position = hit.point;
                    Explode();
                    return;
                }

                transform.position += Velocity * Time.fixedDeltaTime;
                transform.rotation = Quaternion.LookRotation(Velocity) * Quaternion.Euler(90f, 0f, 0f);
            }

            public void Explode()
            {
                if (Exploded) return;
                Exploded = true;

                try
                {
                    ExplosionParameters parameters = new ExplosionParameters(transform.position, RpgAsset.range, EDeathCause.MISSILE, Caller.playerID.steamID);
                    parameters.playerDamage = RpgAsset.playerDamageMultiplier.damage;
                    parameters.zombieDamage = RpgAsset.zombieDamageMultiplier.damage;
                    parameters.animalDamage = RpgAsset.animalDamageMultiplier.damage;
                    parameters.barricadeDamage = RpgAsset.barricadeDamage;
                    parameters.structureDamage = RpgAsset.structureDamage;
                    parameters.vehicleDamage = RpgAsset.vehicleDamage;
                    parameters.resourceDamage = RpgAsset.resourceDamage;
                    parameters.objectDamage = RpgAsset.objectDamage;
                    parameters.damageOrigin = EDamageOrigin.Rocket_Explosion;
                    parameters.penetrateBuildables = true;
                    parameters.launchSpeed = RpgAsset.projectileExplosionLaunchSpeed;
                    
                    DamageTool.explode(parameters, out _);

                    TriggerEffectParameters effectParams = new TriggerEffectParameters(Assets.FindEffectAssetByGuidOrLegacyId(RpgAsset.projectileExplosionEffectGuid, RpgAsset.explosion));
                    effectParams.position = transform.position;
                    effectParams.relevantDistance = EffectManager.LARGE;
                    effectParams.wasInstigatedByPlayer = true;
                    effectParams.reliable = true;
                    EffectManager.triggerEffect(effectParams);

                    Logger.LogInformation($"Rocket {RocketIndex} EXPLODED at {transform.position}");
                }
                catch (Exception ex)
                {
                    Logger.LogError($"Error during Rocket {RocketIndex} explosion: {ex.Message}");
                }

                Destroy(gameObject);
            }

            private void Start()
            {
                // Failsafe explosion after LifeTime
                Invoke(nameof(Explode), LifeTime);
            }
        }

        private static readonly ClientStaticMethod<Vector3, Vector3> SendAirdropState = 
            (ClientStaticMethod<Vector3, Vector3>)typeof(LevelManager).GetField("SendAirdropState", BindingFlags.Static | BindingFlags.NonPublic)?.GetValue(null);

        public AirstrikeService(
            ILogger<AirstrikeService> logger, 
            IUnturnedUserDirectory userDirectory,
            IPermissionChecker permissionChecker,
            IPluginAccessor<AirStrikePlugin> pluginAccessor,
            IStringLocalizer localizer)
        {
            m_Logger = logger;
            m_UserDirectory = userDirectory;
            m_PermissionChecker = permissionChecker;
            m_Plugin = pluginAccessor.Instance!;
            m_Localizer = localizer;
        }

        private async UniTask TriggerSmoke(Vector3 position)
        {
            var config = m_Plugin.Configuration;
            
            // Trigger effects at the target location
            EffectAsset smokeEffect = Assets.find(EAssetType.EFFECT, config.TargetSmokeEffectId) as EffectAsset;
            EffectAsset markerEffect = Assets.find(EAssetType.EFFECT, config.TargetMarkerEffectId) as EffectAsset;

            if (smokeEffect != null)
            {
                TriggerEffectParameters paramsSmoke = new TriggerEffectParameters(smokeEffect);
                paramsSmoke.position = position;
                paramsSmoke.relevantDistance = EffectManager.LARGE;
                EffectManager.triggerEffect(paramsSmoke);
            }

            if (markerEffect != null)
            {
                TriggerEffectParameters paramsMarker = new TriggerEffectParameters(markerEffect);
                paramsMarker.position = position;
                paramsMarker.relevantDistance = EffectManager.LARGE;
                EffectManager.triggerEffect(paramsMarker);
            }

            // Loop for configured duration to keep the smoke visible
            int iterations = Math.Max(1, config.TargetSmokeDuration / 2);
            for (int i = 0; i < iterations; i++)
            {
                if (smokeEffect != null) 
                    EffectManager.triggerEffect(new TriggerEffectParameters(smokeEffect) { position = position, relevantDistance = EffectManager.LARGE });
                
                if (i < iterations - 1) 
                    await UniTask.Delay(TimeSpan.FromSeconds(2));
            }
        }

        public void CallAirstrike(Vector3 targetPosition, SteamPlayer caller)
        {
            var config = m_Plugin.Configuration;
            
            // Play call effect on the player immediately
            EffectAsset callEffect = Assets.find(EAssetType.EFFECT, config.CallEffectId) as EffectAsset;
            if (callEffect != null)
            {
                TriggerEffectParameters paramsCall = new TriggerEffectParameters(callEffect);
                paramsCall.position = caller.player.transform.position;
                paramsCall.relevantDistance = EffectManager.SMALL;
                EffectManager.triggerEffect(paramsCall);
            }

            CheckPermissionAndCall(targetPosition, caller).Forget();
        }

        private async UniTaskVoid CheckPermissionAndCall(Vector3 targetPosition, SteamPlayer caller)
        {
            var config = m_Plugin.Configuration;
            var unturnedUser = m_UserDirectory.GetUser(caller.player);
            ulong steamId = caller.playerID.steamID.m_SteamID;

            // 1. Check Cooldown
            if (m_Cooldowns.TryGetValue(steamId, out float lastUse))
            {
                float timeSinceLastUse = Time.time - lastUse;
                if (timeSinceLastUse < config.Cooldown)
                {
                    float remaining = config.Cooldown - timeSinceLastUse;
                    if (unturnedUser != null)
                    {
                        await unturnedUser.PrintMessageAsync(m_Localizer["cooldown", new { Seconds = remaining.ToString("F1") }]);
                    }
                    return;
                }
            }
            
            // 2. Check Permission
            if (!string.IsNullOrEmpty(config.Permission))
            {
                if (unturnedUser == null || await m_PermissionChecker.CheckPermissionAsync(unturnedUser, config.Permission) != PermissionGrantResult.Grant)
                {
                    m_Logger.LogWarning($"Player {caller.playerID.playerName} tried to call airstrike without permission {config.Permission}");
                    if (unturnedUser != null)
                    {
                        await unturnedUser.PrintMessageAsync(m_Localizer["no_permission"]);
                    }
                    return;
                }
            }

            // 3. Handle Item Consumption (Durability as uses)
            var player = caller.player;
            // Get the item in hand via the page/index from PlayerEquipment
            byte page = player.equipment.equippedPage;
            // Use Reflection to get x and y since they might be private or in a different field
            byte x = (byte)player.equipment.GetType().GetField("equippedX", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public)?.GetValue(player.equipment);
            byte y = (byte)player.equipment.GetType().GetField("equippedY", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public)?.GetValue(player.equipment);
            
            ItemJar jar = player.inventory.getItem(page, player.inventory.getIndex(page, x, y));
            
            if (jar == null || jar.item.id != config.BinocularId)
            {
                m_Logger.LogWarning($"Player {caller.playerID.playerName} called airstrike but is not holding valid item {config.BinocularId}");
                return;
            }

            // In Unturned, quality is 0-100. We'll map UseLimit to quality.
            // If UseLimit is 5, each use is 20 quality.
            byte qualityPerUse = (byte)Math.Max(1, 100 / config.UseLimit);
            
            if (jar.item.quality <= qualityPerUse)
            {
                // Final use - destroy item
                player.inventory.removeItem(page, player.inventory.getIndex(page, x, y));
                if (unturnedUser != null)
                {
                    await unturnedUser.PrintMessageAsync(m_Localizer["broken"]);
                }
            }
            else
            {
                // Reduce quality
                jar.item.quality -= qualityPerUse;
                player.inventory.sendUpdateQuality(page, x, y, jar.item.quality);
                
                int usesLeft = jar.item.quality / qualityPerUse;
                if (unturnedUser != null)
                {
                    await unturnedUser.PrintMessageAsync(m_Localizer["uses_left", new { Uses = usesLeft }]);
                }
            }

            // Update cooldown
            m_Cooldowns[steamId] = Time.time;

            m_Logger.LogInformation($"Calling airstrike at {targetPosition} by {caller.playerID.playerName}");
            if (unturnedUser != null)
            {
                await unturnedUser.PrintMessageAsync(m_Localizer["called", new { Position = targetPosition.ToString("F2") }]);
            }

            // Trigger smoke effect at target
            TriggerSmoke(targetPosition).Forget();
            
            // Calculate plane flight path
            Vector3 direction = new Vector3(UnityEngine.Random.Range(-1f, 1f), 0, UnityEngine.Random.Range(-1f, 1f)).normalized;
            if (direction == Vector3.zero) direction = Vector3.forward;

            Vector3 startPos = targetPosition - direction * config.PlaneDistance;
            startPos.y = config.PlaneHeight;
            
            Vector3 velocity = direction * config.PlaneSpeed;
            
            // DROP DIRECTLY OVER TARGET
            float horizontalLead = 0; 
            
            float distanceToDrop = config.PlaneDistance - horizontalLead;
            float timeToDrop = distanceToDrop / config.PlaneSpeed;

            if (SendAirdropState != null)
            {
                SendAirdropState.InvokeAndLoopback(ENetReliability.Reliable, Provider.GatherRemoteClientConnections(), startPos, velocity);
            }
            else
            {
                m_Logger.LogError("Could not find SendAirdropState method via reflection!");
                // Fallback to legacy if available
                LevelManager.instance.channel.send("tellAirdropState", ESteamCall.ALL, ESteamPacket.UPDATE_RELIABLE_BUFFER, new object[]
                {
                    startPos,
                    direction,
                    config.PlaneSpeed,
                    Provider.modeConfigData.Events.Airdrop_Force,
                    timeToDrop
                });
            }

            // Start the drop sequence
            float carpetDelay = timeToDrop - (config.RocketCount / 2) * config.RocketInterval;
            
            // Subtract a small amount to account for instantiation lag
            await StartDropSequence(targetPosition, direction, carpetDelay - config.InstantiationLag, caller);
        }

        private async UniTask StartDropSequence(Vector3 targetCenter, Vector3 direction, float delay, SteamPlayer caller)
        {
            var config = m_Plugin.Configuration;
            
            m_Logger.LogInformation($"Airstrike sequence started. Waiting {delay:F2}s for plane to reach drop zone.");

            ItemGunAsset rpgAsset = Assets.find(EAssetType.ITEM, config.RocketLauncherId) as ItemGunAsset;
            if (rpgAsset == null || rpgAsset.projectile == null)
            {
                m_Logger.LogError($"Could not find Rocket Launcher asset ({config.RocketLauncherId}) or its projectile!");
                return;
            }

            // Perpendicular direction for lateral spread
            Vector3 lateralDir = Vector3.Cross(direction, Vector3.up).normalized;

            // TRACKING STATE
            float startTime = Time.time;
            float targetDropTime = startTime + delay;
            int rocketsDropped = 0;
            HashSet<int> droppedIndices = new HashSet<int>();

            while (rocketsDropped < config.RocketCount && Time.time < targetDropTime + (config.RocketCount * config.RocketInterval) + 5f)
            {
                float currentTime = Time.time;

                for (int i = 0; i < config.RocketCount; i++)
                {
                    if (droppedIndices.Contains(i)) continue;

                    // Calculate when THIS specific rocket should drop
                    float thisRocketDelay = (i - (config.RocketCount / 2)) * config.RocketInterval;
                    float thisRocketTime = targetDropTime + thisRocketDelay;

                    if (currentTime >= thisRocketTime)
                    {
                        // TIME TO DROP
                        float longitudinalOffset = (i - (config.RocketCount / 2)) * (config.PlaneSpeed * config.RocketInterval);
                        Vector3 dropPos = targetCenter + direction * longitudinalOffset;
                        float lateralOffset = UnityEngine.Random.Range(-config.RocketSpread, config.RocketSpread);
                        dropPos += lateralDir * lateralOffset;

                        try 
                        {
                            SpawnRocket(dropPos, rpgAsset, caller, config.PlaneHeight, direction, i + 1);
                            droppedIndices.Add(i);
                            rocketsDropped++;
                            m_Logger.LogInformation($"Dropped rocket {rocketsDropped}/{config.RocketCount} at {currentTime:F2}s");
                        }
                        catch (Exception ex)
                        {
                            m_Logger.LogError($"Error spawning rocket {i}: {ex.Message}");
                        }
                    }
                }

                await UniTask.Yield();
            }

            if (rocketsDropped < config.RocketCount)
            {
                m_Logger.LogWarning($"Airstrike finished but only dropped {rocketsDropped}/{config.RocketCount} rockets.");
            }
            else
            {
                m_Logger.LogInformation("Airstrike sequence completed successfully.");
            }
        }

        private void SpawnRocket(Vector3 spawnPos, ItemGunAsset rpgAsset, SteamPlayer caller, float height, Vector3 direction, int rocketIndex)
        {
            var config = m_Plugin.Configuration;

            spawnPos.y = height - config.RocketSpawnHeightOffset;

            // Horizontal inertia from the plane
            Vector3 planeVelocity = direction * config.PlaneSpeed;
            Vector3 horizontalInertia = planeVelocity * config.RocketInertiaMultiplier;
            
            // Initial downward push
            Vector3 verticalVelocity = new Vector3(0, -config.RocketSpeedVertical, 0); 
            
            Vector3 totalVelocity = verticalVelocity + horizontalInertia;
            Quaternion rotation = Quaternion.LookRotation(totalVelocity) * Quaternion.Euler(90f, 0f, 0f);
            
            GameObject rocketObj = UnityEngine.Object.Instantiate(rpgAsset.projectile, spawnPos, rotation);
            rocketObj.name = $"AirstrikeRocket_{rocketIndex}";
            rocketObj.layer = 13; 
            rocketObj.SetActive(true);
            
            // REMOVE standard Rocket component
            Rocket standardRocket = rocketObj.GetComponent<Rocket>();
            if (standardRocket != null)
            {
                UnityEngine.Object.Destroy(standardRocket);
            }

            // Add our custom controller with kinematic movement
            var controller = rocketObj.AddComponent<RocketController>();
            controller.RocketIndex = rocketIndex;
            controller.Logger = m_Logger;
            controller.Caller = caller;
            controller.RpgAsset = rpgAsset;
            controller.Velocity = totalVelocity;
            controller.LifeTime = config.RocketLifeTime;

            // Disable standard physics since we handle it in FixedUpdate
            Rigidbody rb = rocketObj.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = true;
                rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
            }

            // Register debris for cleanup
            EffectManager.RegisterDebris(rocketObj);

            // VISIBILITY: Spawn a trail
            SpawnRocketTrail(rocketObj, rocketIndex).Forget();
        }

        private async UniTaskVoid SpawnRocketTrail(GameObject rocketObj, int rocketIndex)
        {
            var config = m_Plugin.Configuration;
            int counts = 0;
            
            EffectAsset trailEffectAsset = Assets.find(EAssetType.EFFECT, config.TrailEffectId) as EffectAsset;

            // Monitor for up to RocketLifeTime + some buffer
            int maxTicks = (int)((config.RocketLifeTime + 5f) / Math.Max(0.01f, config.TrailEffectFrequency));

            while (rocketObj != null && counts < maxTicks)
            {
                Vector3 currentPos = rocketObj.transform.position;

                // Spawn effect on the rocket itself
                if (trailEffectAsset != null)
                {
                    TriggerEffectParameters trailParams = new TriggerEffectParameters(trailEffectAsset);
                    trailParams.position = currentPos;
                    trailParams.relevantDistance = EffectManager.LARGE;
                    EffectManager.triggerEffect(trailParams);
                }
                
                await UniTask.Delay(TimeSpan.FromSeconds(config.TrailEffectFrequency)); 
                counts++;
            }

            if (rocketObj == null)
            {
                m_Logger.LogInformation($"Rocket {rocketIndex} trail ended (Object destroyed). Ticks: {counts}");
            }
            else
            {
                m_Logger.LogWarning($"Rocket {rocketIndex} trail TIMED OUT (Failsafe destroyed). Ticks: {counts}");
            }
        }
    }
}
