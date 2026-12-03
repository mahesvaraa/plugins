using OpenMod.Unturned.Plugins;
using HarmonyLib;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using System;
using Cysharp.Threading.Tasks;
using SDG.Unturned;
using UnityEngine;
using System.Reflection;
using Steamworks;

[assembly: OpenMod.API.Plugins.PluginMetadata(
    "ExplosionLaunch",
    DisplayName = "ExplosionLaunch",
    Author = "YourName"
)]

namespace ExplosionLaunch
{
    public class ExplosionLaunchPlugin : OpenModUnturnedPlugin
    {
        internal static ExplosionLaunchConfig ConfigInstance;
        private Harmony _harmony;

        public ExplosionLaunchPlugin(
            IServiceProvider serviceProvider,
            IConfiguration configuration)
            : base(serviceProvider)
        {
            ConfigInstance = configuration.GetSection("ExplosionLaunch")
                .Get<ExplosionLaunchConfig>() ?? new ExplosionLaunchConfig();
        }

        protected override UniTask OnLoadAsync()
        {
            _harmony = new Harmony("explosion.launch");
            _harmony.PatchAll();

            // Подписываемся на событие урона игрокам
            DamageTool.playerDamaged += OnPlayerDamaged;

            Logger.LogInformation("ExplosionLaunch loaded");
            return UniTask.CompletedTask;
        }

        private void OnPlayerDamaged(Player player, ref EDeathCause cause, ref ELimb limb, ref CSteamID killer, ref Vector3 direction, ref float damage, ref float times, ref bool canDamage)
        {
            Logger.LogInformation($"[ExplosionLaunch] Player damaged: cause={cause}, damage={damage}, originalDirection={direction}");
            
            // Проверяем включен ли плагин для этого типа урона
            bool shouldApply = ConfigInstance.EnableForAllDamage;
            
            if (!shouldApply)
            {
                // Если не для всех, проверяем конкретные типы
                switch (cause)
                {
                    case EDeathCause.GUN:
                    case EDeathCause.GRENADE:
                    case EDeathCause.MISSILE:
                        shouldApply = ConfigInstance.EnableForExplosions;
                        break;
                    case EDeathCause.MELEE:
                    case EDeathCause.PUNCH:
                        shouldApply = ConfigInstance.EnableForMelee;
                        break;
                    default:
                        shouldApply = ConfigInstance.EnableForBullets;
                        break;
                }
            }
            
            if (!shouldApply)
            {
                Logger.LogInformation($"[ExplosionLaunch] Damage type disabled, skipping");
                return;
            }

            if (!canDamage || player == null || player.life.isDead)
            {
                Logger.LogInformation($"[ExplosionLaunch] Player null or dead, skipping");
                return;
            }

            // Нормализуем направление и добавляем вертикальный компонент
            Vector3 launchDir = direction.normalized;
            if (launchDir == Vector3.zero)
                launchDir = player.transform.forward;

            launchDir.y = Mathf.Clamp(launchDir.y + ConfigInstance.VerticalBoost, 0.2f, ConfigInstance.MaxVertical);
            launchDir = launchDir.normalized;

            // Применяем нашу силу через телепортацию с задержкой для физики
            Vector3 addedForce = launchDir * ConfigInstance.PlayerForce;
            Vector3 newPosition = player.transform.position + addedForce;

            // Проверяем что новая позиция не внутри земли/объектов
            if (Physics.CheckSphere(newPosition, 0.5f))
            {
                Logger.LogInformation($"[ExplosionLaunch] New position blocked, using smaller force");
                newPosition = player.transform.position + (launchDir * ConfigInstance.PlayerForce * 0.3f);
            }

            // Телепортируем игрока с сохранением углов обзора
            player.teleportToLocation(newPosition, player.look.yaw);
            
            Logger.LogInformation($"[ExplosionLaunch] Applied knockback via teleport: addedForce={addedForce}, newPosition={newPosition}");
        }

        protected override UniTask OnUnloadAsync()
        {
            // Отписываемся от события
            DamageTool.playerDamaged -= OnPlayerDamaged;
            
            _harmony?.UnpatchAll("explosion.launch");
            return UniTask.CompletedTask;
        }
    }
}
