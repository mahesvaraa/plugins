using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using HarmonyLib;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using OpenMod.API.Plugins;
using OpenMod.Unturned.Plugins;
using SDG.Unturned;
using UnityEngine;

[assembly: PluginMetadata("GrenadierZombies", DisplayName = "GrenadierZombies", Author = "Danil", Website = "https://github.com/danil/GrenadierZombies")]

namespace GrenadierZombies
{
    public class GrenadierPlugin : OpenModUnturnedPlugin
    {
        public static GrenadierPlugin Instance { get; private set; }
        public GrenadierConfiguration ConfigurationInstance { get; private set; }

        private Harmony m_Harmony;
        private readonly Dictionary<Zombie, float> m_ZombieCooldowns = new Dictionary<Zombie, float>();
        private readonly HashSet<Zombie> m_ZombiesThrowing = new HashSet<Zombie>();

        public GrenadierPlugin(IServiceProvider serviceProvider) : base(serviceProvider)
        {
            Instance = this;
        }

        protected override async UniTask OnLoadAsync()
        {
            ConfigurationInstance = Configuration.Get<GrenadierConfiguration>() ?? new GrenadierConfiguration();

            if (ConfigurationInstance.ZombieSettings == null)
            {
                ConfigurationInstance.ZombieSettings = new Dictionary<string, ZombieGrenadierSettings>(StringComparer.OrdinalIgnoreCase);
            }

            if (!ConfigurationInstance.ZombieSettings.ContainsKey("NORMAL"))
            {
                ConfigurationInstance.ZombieSettings["NORMAL"] = new ZombieGrenadierSettings { Enabled = true, Chance = 1.0f };
            }
            if (!ConfigurationInstance.ZombieSettings.ContainsKey("ACID"))
            {
                ConfigurationInstance.ZombieSettings["ACID"] = new ZombieGrenadierSettings { Enabled = true, Chance = 1.0f };
            }

            try
            {
                m_Harmony = new Harmony("com.danil.grenadierzombies");
                m_Harmony.PatchAll(typeof(GrenadierPlugin).Assembly);
                Logger.LogInformation("GrenadierZombies Harmony patches applied successfully!");
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Failed to apply GrenadierZombies Harmony patches.");
            }

            Logger.LogInformation("GrenadierZombies loaded successfully!");
            await UniTask.CompletedTask;
        }

        protected override async UniTask OnUnloadAsync()
        {
            try
            {
                m_Harmony?.UnpatchAll("com.danil.grenadierzombies");
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Failed to unpatch GrenadierZombies.");
            }

            m_ZombieCooldowns.Clear();
            m_ZombiesThrowing.Clear();
            Logger.LogInformation("GrenadierZombies unloaded.");
            await UniTask.CompletedTask;
        }

        public ZombieGrenadierSettings GetSettingsFor(Zombie zombie)
        {
            if (zombie == null)
            {
                return null;
            }

            var config = ConfigurationInstance;
            if (config == null || !config.Enabled || config.ZombieSettings == null)
            {
                return null;
            }

            string spec = zombie.speciality.ToString().ToUpperInvariant();
            if (spec == "NONE")
            {
                spec = "NORMAL";
            }

            foreach (var kvp in config.ZombieSettings)
            {
                if (string.Equals(kvp.Key, spec, StringComparison.OrdinalIgnoreCase))
                {
                    return kvp.Value;
                }
            }

            return null;
        }

        public void CheckZombieTick(Zombie zombie)
        {
            if (zombie == null || zombie.isDead || zombie.player == null)
            {
                return;
            }

            // Acid zombies have vanilla spit timer; we intercept sendZombieAcid for them
            if (zombie.speciality == EZombieSpeciality.ACID ||
                zombie.speciality == EZombieSpeciality.BOSS_NUCLEAR ||
                zombie.speciality == EZombieSpeciality.BOSS_ALL ||
                zombie.speciality == EZombieSpeciality.BOSS_BUAK_FINAL)
            {
                return;
            }

            if (m_ZombiesThrowing.Contains(zombie))
            {
                return;
            }

            var settings = GetSettingsFor(zombie);
            if (settings == null || !settings.Enabled)
            {
                return;
            }

            // Apply custom movement style if specified
            if (!string.IsNullOrEmpty(settings.MovementStyle) && !settings.MovementStyle.Equals("Default", StringComparison.OrdinalIgnoreCase))
            {
                ApplyMovementStyle(zombie, settings);
            }

            float currentTime = Time.time;
            if (m_ZombieCooldowns.TryGetValue(zombie, out float lastTime))
            {
                if (currentTime - lastTime < settings.CooldownSeconds)
                {
                    return;
                }
            }

            float dist = Vector3.Distance(zombie.transform.position, zombie.player.transform.position);
            if (dist < settings.MinDistance || dist > settings.MaxDistance)
            {
                return;
            }

            m_ZombieCooldowns[zombie] = currentTime;

            if (settings.Chance < 1.0f && UnityEngine.Random.value > settings.Chance)
            {
                return;
            }

            Logger.LogInformation($"[GrenadierZombies] {zombie.speciality} zombie (ID {zombie.id}) initiating grenade throw at player (Distance: {dist:F1}m)!");

            ExecuteThrowSequence(zombie, settings).Forget();
        }

        private void ApplyMovementStyle(Zombie zombie, ZombieGrenadierSettings settings)
        {
            string style = settings.MovementStyle.ToLowerInvariant();
            if (style == "sprinter" || style == "sprint")
            {
                if (zombie.speciality != EZombieSpeciality.SPRINTER)
                {
                    ZombieManager.sendZombieSpeciality(zombie, EZombieSpeciality.SPRINTER);
                }
            }
            else if (style == "crawler" || style == "crawl")
            {
                if (zombie.speciality != EZombieSpeciality.CRAWLER)
                {
                    ZombieManager.sendZombieSpeciality(zombie, EZombieSpeciality.CRAWLER);
                }
            }
            else if (style.StartsWith("walk_") && byte.TryParse(style.Substring(5), out byte moveIdx))
            {
                if (zombie.move != moveIdx)
                {
                    zombie.move = moveIdx;
                }
            }
        }

        private async UniTaskVoid ExecuteThrowSequence(Zombie zombie, ZombieGrenadierSettings settings)
        {
            m_ZombiesThrowing.Add(zombie);
            try
            {
                string anim = settings.Animation ?? "Spit";
                CommandZAnim.PlayAnimation(zombie, anim);

                // Delay until the release moment of the specific animation
                int delayMs = anim.ToLowerInvariant() switch
                {
                    "boulder" or "throw" => 1100,
                    "attack" => 600,
                    "charge" or "spark" => 1200,
                    "stomp" or "wind" => 1000,
                    "breath" or "fire" => 1000,
                    _ => 900
                };

                await UniTask.Delay(TimeSpan.FromMilliseconds(delayMs));
                await UniTask.SwitchToMainThread();

                if (zombie == null || zombie.isDead)
                {
                    return;
                }

                Player targetPlayer = zombie.player;
                Vector3 origin = zombie.transform.position + Vector3.up * zombie.transform.localScale.y * 1.75f;
                Vector3 direction;

                if (targetPlayer != null && !targetPlayer.life.isDead)
                {
                    Vector3 diff = targetPlayer.transform.position - zombie.transform.position;
                    float dist = diff.magnitude;
                    diff += Vector3.up * dist * 0.25f;
                    direction = diff.normalized;
                }
                else
                {
                    direction = zombie.transform.forward + Vector3.up * 0.2f;
                    direction.Normalize();
                }

                ThrowGrenade(zombie, origin, direction, settings);
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "[GrenadierZombies] Exception in ExecuteThrowSequence:");
            }
            finally
            {
                if (zombie != null)
                {
                    m_ZombiesThrowing.Remove(zombie);
                }
            }
        }

        public void ThrowGrenade(Zombie zombie, Vector3 origin, Vector3 direction, ZombieGrenadierSettings settings = null)
        {
            try
            {
                if (settings == null)
                {
                    settings = GetSettingsFor(zombie);
                }

                if (settings == null || !settings.Enabled)
                {
                    return;
                }

                ushort itemId = settings.GrenadeType == GrenadeType.Impact ? (ushort)1520 : (ushort)254;

                GameObject prefab = null;
                if (Assets.find(EAssetType.ITEM, itemId) is ItemThrowableAsset itemAsset)
                {
                    prefab = itemAsset.throwable;
                }

                if (prefab == null)
                {
                    prefab = Resources.Load<GameObject>("Characters/Acid_Projectile_Server");
                }

                if (prefab == null)
                {
                    Logger.LogWarning("[GrenadierZombies] Prefab could not be loaded!");
                    return;
                }

                Vector3 spawnPos = origin + direction * 1.2f;
                Quaternion rotation = Quaternion.LookRotation(direction);
                GameObject obj = UnityEngine.Object.Instantiate(prefab, spawnPos, rotation);
                obj.name = $"ZombieGrenade_{zombie.speciality}_{settings.GrenadeType}";
                obj.layer = 13;
                obj.SetActive(true);
                EffectManager.RegisterDebris(obj);

                Transform trap = obj.transform.Find("Trap");
                if (trap != null)
                {
                    var vanillaAcid = trap.GetComponent<Acid>();
                    if (vanillaAcid != null)
                    {
                        UnityEngine.Object.Destroy(vanillaAcid);
                    }
                }

                Rigidbody rb = obj.GetComponent<Rigidbody>();
                if (rb != null)
                {
                    rb.isKinematic = true;
                    rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
                }

                var controller = obj.AddComponent<GrenadierProjectile>();
                controller.Thrower = zombie;
                controller.Type = settings.GrenadeType;
                controller.FuseSeconds = settings.FuseSeconds;
                controller.ExplosionEffectId = settings.ExplosionEffectId;
                controller.ExplosionRadius = settings.ExplosionRadius;
                controller.PlayerDamage = settings.PlayerDamage;
                controller.ZombieDamage = settings.ZombieDamage;
                controller.BarricadeDamage = settings.BarricadeDamage;
                controller.VehicleDamage = settings.VehicleDamage;

                Vector3 throwVelocity = direction * settings.ThrowForce;
                controller.Velocity = throwVelocity;

                Logger.LogInformation($"[GrenadierZombies] {zombie.speciality} zombie (ID {zombie.id}) threw grenade ({settings.GrenadeType}) with velocity {throwVelocity}!");

                SpawnGrenadeTrail(obj, controller, settings).Forget();
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "[GrenadierZombies] Error in ThrowGrenade:");
            }
        }

        private async UniTaskVoid SpawnGrenadeTrail(GameObject grenadeObj, GrenadierProjectile controller, ZombieGrenadierSettings settings)
        {
            EffectAsset trailEffect = Assets.find(EAssetType.EFFECT, settings.TrailEffectId) as EffectAsset
                                   ?? Assets.find(EAssetType.EFFECT, 12) as EffectAsset;

            while (grenadeObj != null && controller != null && !controller.Exploded)
            {
                Vector3 currentPos = grenadeObj.transform.position;

                if (trailEffect != null)
                {
                    TriggerEffectParameters trailParams = new TriggerEffectParameters(trailEffect)
                    {
                        position = currentPos,
                        relevantDistance = EffectManager.LARGE,
                        reliable = true
                    };
                    if (controller.Velocity.sqrMagnitude > 0.01f)
                    {
                        trailParams.SetDirection(controller.Velocity.normalized);
                    }
                    EffectManager.triggerEffect(trailParams);
                }

                await UniTask.Delay(TimeSpan.FromSeconds(Math.Max(0.01f, settings.TrailEffectFrequency)));
            }
        }
    }

    [HarmonyPatch(typeof(ZombieManager))]
    [HarmonyPatch(nameof(ZombieManager.sendZombieAcid))]
    public static class ZombieManager_SendZombieAcid_Patch
    {
        [HarmonyPrefix]
        public static bool Prefix(Zombie zombie, Vector3 origin, Vector3 direction)
        {
            try
            {
                if (GrenadierPlugin.Instance != null)
                {
                    var settings = GrenadierPlugin.Instance.GetSettingsFor(zombie);
                    if (settings != null && settings.Enabled)
                    {
                        GrenadierPlugin.Instance.ThrowGrenade(zombie, origin, direction, settings);
                        return false;
                    }
                }
            }
            catch (Exception ex)
            {
                UnturnedLog.exception(ex, "[GrenadierZombies] Error in sendZombieAcid prefix:");
            }

            return true;
        }
    }

    [HarmonyPatch(typeof(Zombie))]
    [HarmonyPatch(nameof(Zombie.tick))]
    public static class Zombie_Tick_Patch
    {
        [HarmonyPostfix]
        public static void Postfix(Zombie __instance)
        {
            if (Provider.isServer && __instance != null)
            {
                GrenadierPlugin.Instance?.CheckZombieTick(__instance);
            }
        }
    }
}
