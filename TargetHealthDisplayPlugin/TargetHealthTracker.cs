using System;
using UnityEngine;
using SDG.Unturned;
using Microsoft.Extensions.Logging;

namespace TargetHealthDisplayPlugin
{
    public class TargetHealthTracker : MonoBehaviour
    {
        private TargetHealthDisplayConfig m_Config;
        private ILogger<TargetHealthDisplayPlugin> m_Logger;
        private Player m_Player;
        private float m_LastUpdateTime;
        private GameObject m_LastTarget;
        private float m_HideTimer;
        private bool m_ShowingEffect;

        public void Initialize(TargetHealthDisplayConfig config, ILogger<TargetHealthDisplayPlugin> logger)
        {
            m_Config = config;
            m_Logger = logger;
            m_Player = GetComponent<Player>();
        }

        public void Cleanup()
        {
            HideEffect();
        }

        public Player GetPlayer()
        {
            return m_Player;
        }

        void Update()
        {
            if (m_Player == null || m_Player.life.isDead)
                return;

            // Log basic info every 5 seconds
            if (Time.time % 5f < 0.1f)
            {
                m_Logger?.LogDebug($"[TargetHealth] Tracker active for player {m_Player.channel.owner.playerID.steamID}");
            }

            // Update target checking at specified interval
            if (Time.time - m_LastUpdateTime >= m_Config.HideDelay)
            {
                CheckTarget();
                m_LastUpdateTime = Time.time;
            }

            // Handle hide timer
            if (m_ShowingEffect && m_HideTimer > 0)
            {
                m_HideTimer -= Time.deltaTime;
                if (m_HideTimer <= 0)
                {
                    HideEffect();
                }
            }
        }

        private void CheckTarget()
        {
            m_Logger?.LogDebug($"[TargetHealth] Starting target check for player {m_Player.channel.owner.playerID.steamID}");
            
            // Raycast to find target
            var ray = new Ray(m_Player.look.aim.position, m_Player.look.aim.forward);
            m_Logger?.LogDebug($"[TargetHealth] Raycast from position: {m_Player.look.aim.position}, direction: {m_Player.look.aim.forward}, distance: {m_Config.MaxRayDistance}");
            
            if (Physics.Raycast(ray, out RaycastHit hit, m_Config.MaxRayDistance, RayMasks.DAMAGE_CLIENT))
            {
                m_Logger?.LogDebug($"[TargetHealth] Raycast hit: {hit.collider.name} at distance {hit.distance}");
                
                var target = GetTargetFromHit(hit);
                if (target != null)
                {
                    m_Logger?.LogDebug($"[TargetHealth] Found target: {target.name}");
                    
                    if (target != m_LastTarget)
                    {
                        // New target, update display
                        m_LastTarget = target;
                        UpdateHealthDisplay(target);
                        m_Logger?.LogDebug($"[TargetHealth] New target detected, updating display");
                    }
                    else
                    {
                        // Same target, just reset hide timer
                        m_HideTimer = m_Config.HideDelay;
                        m_Logger?.LogDebug($"[TargetHealth] Same target, resetting timer");
                    }
                    return;
                }
                else
                {
                    m_Logger?.LogDebug($"[TargetHealth] Raycast hit but no valid target found");
                }
            }
            else
            {
                m_Logger?.LogDebug($"[TargetHealth] No raycast hit");
            }

            // No target found, start hide timer
            if (m_ShowingEffect)
            {
                m_HideTimer = m_Config.HideDelay;
                m_Logger?.LogDebug($"[TargetHealth] No target, starting hide timer");
            }
            m_LastTarget = null;
        }

        private GameObject GetTargetFromHit(RaycastHit hit)
        {
            var collider = hit.collider;
            if (collider == null) return null;

            // Check if it's a player
            var player = collider.GetComponent<Player>();
            if (player != null)
            {
                return player.gameObject;
            }

            // Check if it's a zombie
            var zombie = collider.GetComponent<Zombie>();
            if (zombie != null)
            {
                return zombie.gameObject;
            }

            return null;
        }

        private string GetTargetType(GameObject target)
        {
            if (target.GetComponent<Player>() != null)
                return "Player";
            if (target.GetComponent<Zombie>() != null)
                return "Zombie";
                
            return "Unknown";
        }

        private float GetTargetHealth(GameObject target)
        {
            try
            {
                // Player health
                var player = target.GetComponent<Player>();
                if (player != null)
                {
                    return player.life.health;
                }

                // Zombie health
                var zombie = target.GetComponent<Zombie>();
                if (zombie != null)
                {
                    // Use estimated zombie health
                    return 100f;
                }
            }
            catch (Exception ex)
            {
                m_Logger?.LogError($"Error getting target health: {ex.Message}");
            }

            return 0f;
        }

        private string GetTargetName(GameObject target)
        {
            try
            {
                var player = target.GetComponent<Player>();
                if (player != null)
                {
                    return player.channel.owner.playerID.steamID.ToString();
                }
            }
            catch (Exception ex)
            {
                m_Logger?.LogError($"Error getting target name: {ex.Message}");
            }

            return "";
        }

        private void UpdateHealthDisplay(GameObject target)
        {
            if (target == null) return;

            string targetType = GetTargetType(target);
            float health = GetTargetHealth(target);
            string targetName = GetTargetName(target);

            // Format effect text - using the format requested by user
            string effectText = $"{targetType}|{health}|{targetName}";
            
            m_Logger?.LogInformation($"[TargetHealth] Updating display: Type={targetType}, Health={health}, Name={targetName}, EffectText='{effectText}'");

            // Show the effect
            ShowEffect(effectText);
            m_HideTimer = m_Config.HideDelay;
        }

        private void ShowEffect(string text)
        {
            try
            {
                if (m_Player != null)
                {
                    // Send the effect to the player using player ID as short
                    var playerId = (short)m_Player.channel.owner.playerID.steamID.m_SteamID;
                    m_Logger?.LogInformation($"[TargetHealth] Sending effect: EffectId={m_Config.EffectId}, PlayerId={playerId}, Text='{text}', Show=true");
                    
                    EffectManager.sendUIEffect(m_Config.EffectId, playerId, true, text);
                    m_ShowingEffect = true;
                    
                    m_Logger?.LogInformation($"[TargetHealth] Effect sent successfully");
                }
                else
                {
                    m_Logger?.LogError("[TargetHealth] Cannot show effect - player is null");
                }
            }
            catch (Exception ex)
            {
                m_Logger?.LogError($"[TargetHealth] Error showing effect: {ex.Message}");
            }
        }

        private void HideEffect()
        {
            try
            {
                if (m_Player != null && m_ShowingEffect)
                {
                    // Clear the effect
                    var playerId = (short)m_Player.channel.owner.playerID.steamID.m_SteamID;
                    m_Logger?.LogInformation($"[TargetHealth] Hiding effect: EffectId={m_Config.EffectId}, PlayerId={playerId}, Show=false");
                    
                    EffectManager.sendUIEffect(m_Config.EffectId, playerId, false);
                    m_ShowingEffect = false;
                    
                    m_Logger?.LogInformation($"[TargetHealth] Effect hidden successfully");
                }
                else
                {
                    m_Logger?.LogDebug("[TargetHealth] Cannot hide effect - player is null or effect not showing");
                }
            }
            catch (Exception ex)
            {
                m_Logger?.LogError($"[TargetHealth] Error hiding effect: {ex.Message}");
            }
        }
    }
}
