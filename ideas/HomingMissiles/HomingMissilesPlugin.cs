using System;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using HarmonyLib;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using OpenMod.API.Plugins;
using OpenMod.Unturned.Plugins;
using SDG.Unturned;
using UnityEngine;

[assembly: PluginMetadata("HomingMissiles", DisplayName = "Homing Missiles", Author = "Danil")]

namespace HomingMissiles
{
    public class HomingMissilesPlugin : OpenModUnturnedPlugin
    {
        private readonly IConfiguration m_Configuration;
        private readonly IStringLocalizer m_StringLocalizer;
        private readonly ILogger<HomingMissilesPlugin> m_Logger;
        private Harmony m_Harmony;

        public static HomingMissilesPlugin Instance { get; private set; }
        public HomingMissilesConfiguration Config { get; private set; }
        public IStringLocalizer StringLocalizer => m_StringLocalizer;
        public ILogger<HomingMissilesPlugin> PluginLogger => m_Logger;

        public HomingMissilesPlugin(
            IConfiguration configuration,
            IStringLocalizer stringLocalizer,
            ILogger<HomingMissilesPlugin> logger,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_Configuration = configuration;
            m_StringLocalizer = stringLocalizer;
            m_Logger = logger;
            Instance = this;
        }

        protected override async UniTask OnLoadAsync()
        {
            Config = new HomingMissilesConfiguration();
            m_Configuration.Bind(Config);

            m_Harmony = new Harmony("com.danil.homingmissiles");
            m_Harmony.PatchAll(GetType().Assembly);

            UseableGun.onProjectileSpawned += OnProjectileSpawned;

            m_Logger.LogInformation("HomingMissiles plugin loaded successfully!");
            await UniTask.CompletedTask;
        }

        protected override async UniTask OnUnloadAsync()
        {
            UseableGun.onProjectileSpawned -= OnProjectileSpawned;

            m_Harmony?.UnpatchAll(m_Harmony.Id);
            m_Harmony = null;
            Instance = null;

            m_Logger.LogInformation("HomingMissiles plugin unloaded.");
            await UniTask.CompletedTask;
        }

        private void OnProjectileSpawned(UseableGun sender, GameObject projectile)
        {
            if (!Provider.isServer || sender == null || projectile == null) return;

            if (sender.equippedGunAsset == null || sender.equippedGunAsset.id != Config.LauncherItemId)
            {
                return;
            }

            Vector3 forward = sender.player.look.aim.forward;

            // 1. Полностью гасим и снимаем ванильный прямолетящий скрипт Rocket
            var vanillaRocket = projectile.GetComponent<Rocket>();
            if (vanillaRocket != null)
            {
                UnityEngine.Object.Destroy(vanillaRocket);
            }

            // 2. Если включена замена снаряда — мгновенно отключаем и уничтожаем оригинальный снаряд
            if (Config.ExplodeOriginalOnLaunch)
            {
                // Отключаем GameObject и физику прямо сейчас, не дожидаясь конца кадра
                var rb = projectile.GetComponent<Rigidbody>();
                if (rb != null)
                {
                    rb.velocity = Vector3.zero;
                    rb.isKinematic = true;
                }
                projectile.SetActive(false);
                UnityEngine.Object.Destroy(projectile);

                // Создаем единственную самонаводящуюся ракету
                Vector3 spawnPos = sender.player.look.aim.position + forward * 1.0f;
                GameObject homingObj = UnityEngine.Object.Instantiate(
                    sender.equippedGunAsset.projectile,
                    spawnPos,
                    Quaternion.LookRotation(forward)
                );

                var homingVanilla = homingObj.GetComponent<Rocket>();
                if (homingVanilla != null)
                {
                    UnityEngine.Object.Destroy(homingVanilla);
                }

                var homing = homingObj.AddComponent<HomingMissileController>();
                homing.Initialize(sender.player, Config, forward);
            }
            else
            {
                // Управляем исходным снарядом
                var homing = projectile.GetComponent<HomingMissileController>();
                if (homing == null)
                {
                    homing = projectile.AddComponent<HomingMissileController>();
                }
                homing.Initialize(sender.player, Config, forward);
            }

            m_Logger.LogInformation($"[HomingMissiles] Launched single homing missile for {sender.player.channel.owner.playerID.characterName}");
        }
    }
}
