using System;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using OpenMod.API.Ioc;
using OpenMod.Core.Helpers;
using OpenMod.Unturned.Users;
using SDG.Unturned;
using Steamworks;
using UnityEngine;

namespace MegaBoss.Services
{
    [ServiceImplementation(Lifetime = Microsoft.Extensions.DependencyInjection.ServiceLifetime.Singleton)]
    public class BossService : IBossService, IDisposable
    {
        private readonly IConfiguration m_Configuration;
        private readonly ILogger<BossService> m_Logger;

        private Player? m_BossPlayer;
        private float m_CurrentHealth;
        private float m_MaxHealth;
        private bool m_IsActive;

        public bool IsActive => m_IsActive;
        public Player? BossPlayer => m_BossPlayer;
        public float CurrentHealth => m_CurrentHealth;
        public float MaxHealth => m_MaxHealth;

        public BossService(IConfiguration configuration, ILogger<BossService> logger)
        {
            m_Configuration = configuration;
            m_Logger = logger;

            DamageTool.damagePlayerRequested += OnDamagePlayerRequested;
            Provider.onEnemyDisconnected += OnEnemyDisconnected;
        }

        public bool MakeBoss(Player player)
        {
            if (m_IsActive)
            {
                return false;
            }

            m_BossPlayer = player;
            m_MaxHealth = m_Configuration.GetValue<float>("boss:maxHealth", 3000f);
            m_CurrentHealth = m_MaxHealth;
            m_IsActive = true;

            // Применяем модификаторы движения
            float speedMult = m_Configuration.GetValue<float>("boss:speedMultiplier", 0.85f);
            float jumpMult = m_Configuration.GetValue<float>("boss:jumpMultiplier", 1.3f);

            player.movement.sendPluginSpeedMultiplier(speedMult);
            player.movement.sendPluginJumpMultiplier(jumpMult);

            // Надеваем костюм мегазомби, если настроен предмет
            ushort shirtId = m_Configuration.GetValue<ushort>("boss:costumeItemId", 35001);
            if (shirtId != 0)
            {
                player.clothing.askWearShirt(shirtId, 100, Array.Empty<byte>(), true);
            }

            // Восстанавливаем полное здоровье игрока
            player.life.askHeal(100, true, true);

            string name = player.channel.owner.playerID.characterName;
            string msg = $"<color=red>[MegaBoss]</color> Игрок <color=yellow>{name}</color> стал Мега-Боссом! Здоровье: {m_MaxHealth:0} HP!";
            ChatManager.serverSendMessage(msg, Color.red, null, null, EChatMode.GLOBAL, null, true);

            m_Logger.LogInformation("Player {0} became MegaBoss with {1} HP", name, m_MaxHealth);
            return true;
        }

        public void StopBoss()
        {
            if (!m_IsActive)
            {
                return;
            }

            ResetBossPlayer();
            m_IsActive = false;

            string msg = "<color=red>[MegaBoss]</color> Ивент Мега-Босса был завершен.";
            ChatManager.serverSendMessage(msg, Color.yellow, null, null, EChatMode.GLOBAL, null, true);
        }

        private void OnBossDied()
        {
            if (!m_IsActive || m_BossPlayer == null)
            {
                return;
            }

            string name = m_BossPlayer.channel.owner.playerID.characterName;
            ResetBossPlayer();
            m_IsActive = false;

            string msg = $"<color=red>[MegaBoss]</color> Мега-Босс <color=yellow>{name}</color> был повержен!";
            ChatManager.serverSendMessage(msg, Color.green, null, null, EChatMode.GLOBAL, null, true);
        }

        private void ResetBossPlayer()
        {
            if (m_BossPlayer != null)
            {
                // Сбрасываем множители скорости на обычные 1.0
                m_BossPlayer.movement.sendPluginSpeedMultiplier(1.0f);
                m_BossPlayer.movement.sendPluginJumpMultiplier(1.0f);
                m_BossPlayer = null;
            }
        }

        private void OnDamagePlayerRequested(ref DamagePlayerParameters parameters, ref bool shouldAllow)
        {
            if (!m_IsActive || m_BossPlayer == null)
            {
                return;
            }

            // 1. Урон по Мега-Боссу
            if (parameters.player == m_BossPlayer)
            {
                float damage = parameters.damage * parameters.times;
                m_CurrentHealth -= damage;

                if (m_CurrentHealth <= 0f)
                {
                    m_CurrentHealth = 0f;
                    shouldAllow = true;
                    OnBossDied();
                }
                else
                {
                    // Поглощаем урон и держим стандартное здоровье игрока на 100%
                    parameters.damage = 0f;
                    m_BossPlayer.life.askHeal(100, true, true);
                }
                return;
            }

            // 2. Удар Мега-Босса по другим игрокам (кулаками / оружием)
            if (parameters.killer == m_BossPlayer.channel.owner.playerID.steamID)
            {
                float customMeleeDamage = m_Configuration.GetValue<float>("boss:meleeDamage", 75f);
                float knockbackForce = m_Configuration.GetValue<float>("boss:knockbackForce", 15f);

                parameters.damage = customMeleeDamage;

                // Отбрасывание жертвы назад
                Vector3 knockbackDir = (parameters.player.transform.position - m_BossPlayer.transform.position).normalized;
                knockbackDir.y = 0.3f;
                parameters.player.transform.position += knockbackDir * (knockbackForce * 0.2f);
            }
        }

        private void OnEnemyDisconnected(SteamPlayer steamPlayer)
        {
            if (m_IsActive && m_BossPlayer != null && steamPlayer.player == m_BossPlayer)
            {
                StopBoss();
            }
        }

        public void Dispose()
        {
            DamageTool.damagePlayerRequested -= OnDamagePlayerRequested;
            Provider.onEnemyDisconnected -= OnEnemyDisconnected;
            ResetBossPlayer();
        }
    }
}
