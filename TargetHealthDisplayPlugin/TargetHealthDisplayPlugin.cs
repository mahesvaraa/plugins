using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Logging;
using OpenMod.API.Plugins;
using OpenMod.Unturned.Plugins;
using SDG.Unturned;
using SDG.NetTransport;
using UnityEngine;

[assembly: PluginMetadata("TargetHealthDisplay", DisplayName = "Target Health Display", Author = "YourName")]

namespace TargetHealthDisplayPlugin
{
    public class TargetHealthDisplayConfig
    {
        public ushort EffectId { get; set; } = 148;
        public float HideDelay { get; set; } = 2.0f;
        public float MaxRayDistance { get; set; } = 100f;
    }

    public class TargetHealthDisplayUpdater : MonoBehaviour
    {
        public TargetHealthDisplayPlugin Plugin { get; set; }

        void Update()
        {
            Plugin?.UpdateEffects();
        }
    }

    public class TargetHealthDisplayPlugin : OpenModUnturnedPlugin
    {
        private readonly ILogger<TargetHealthDisplayPlugin> m_Logger;
        private TargetHealthDisplayConfig m_Config;
        private readonly Dictionary<SteamPlayer, float> m_HideTimers = new Dictionary<SteamPlayer, float>();
        private readonly Dictionary<SteamPlayer, List<short>> m_PlayerEffectKeys = new Dictionary<SteamPlayer, List<short>>();
        private TargetHealthDisplayUpdater m_Updater;

        private short m_NextEffectKey = 27520; // Start from 27520 and increment

        public TargetHealthDisplayPlugin(
            ILogger<TargetHealthDisplayPlugin> logger,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_Logger = logger;
        }

        protected override UniTask OnLoadAsync()
        {
            LoadConfiguration();
            
            // Create updater component
            var gameObject = new GameObject("TargetHealthDisplayUpdater");
            gameObject.AddComponent<TargetHealthDisplayUpdater>().Plugin = this;
            UnityEngine.Object.DontDestroyOnLoad(gameObject);
            
            // Subscribe to native Unturned damage events
            DamageTool.damagePlayerRequested += OnPlayerDamageRequested;
            DamageTool.damageZombieRequested += OnZombieDamageRequested;
            
            m_Logger.LogInformation("[TargetHealth] Subscribed to damagePlayerRequested and damageZombieRequested events");
            m_Logger.LogInformation($"TargetHealthDisplay plugin loaded! Effect ID: {m_Config.EffectId}");
            return UniTask.CompletedTask;
        }

        protected override UniTask OnUnloadAsync()
        {
            // Unsubscribe from events
            DamageTool.damagePlayerRequested -= OnPlayerDamageRequested;
            DamageTool.damageZombieRequested -= OnZombieDamageRequested;
            
            m_HideTimers.Clear();
            m_PlayerEffectKeys.Clear();
            m_Logger.LogInformation("TargetHealthDisplay plugin unloaded!");
            return UniTask.CompletedTask;
        }

        public void UpdateEffects()
        {
            // Update hide timers
            var keysToRemove = new List<SteamPlayer>();
            
            // Create a snapshot of timers to avoid modification during enumeration
            var timerSnapshot = new Dictionary<SteamPlayer, float>(m_HideTimers);
            
            foreach (var kvp in timerSnapshot)
            {
                if (!m_HideTimers.ContainsKey(kvp.Key))
                    continue; // Skip if already removed
                    
                m_HideTimers[kvp.Key] -= Time.deltaTime;
                
                if (m_HideTimers[kvp.Key] <= 0)
                {
                    // Clear ALL effects for this player
                    try
                    {
                        var transportConnection = Provider.findTransportConnection(kvp.Key.playerID.steamID);
                        
                        if (transportConnection != null && m_PlayerEffectKeys.ContainsKey(kvp.Key))
                        {
                            m_Logger.LogInformation($"[TargetHealth] Clearing {m_PlayerEffectKeys[kvp.Key].Count} effects for player {kvp.Key.playerID.steamID}");
                            
                            // Clear all effect keys for this player
                            foreach (var effectKey in m_PlayerEffectKeys[kvp.Key])
                            {
                                EffectManager.askEffectClearByID(m_Config.EffectId, transportConnection);
                                EffectManager.sendUIEffect(m_Config.EffectId, effectKey, transportConnection, false);
                                m_Logger.LogInformation($"[TargetHealth] Cleared effect with key {effectKey} for player {kvp.Key.playerID.steamID}");
                            }
                            
                            // Also try clearing by EffectId directly
                            EffectManager.askEffectClearByID(m_Config.EffectId, transportConnection);
                        }
                        else
                        {
                            m_Logger.LogWarning($"[TargetHealth] Could not find transport connection or effect keys for player {kvp.Key.playerID.steamID}");
                        }
                        
                        keysToRemove.Add(kvp.Key);
                    }
                    catch (Exception ex)
                    {
                        m_Logger.LogError($"[TargetHealth] Error hiding effect: {ex.Message}");
                        keysToRemove.Add(kvp.Key);
                    }
                }
            }
            
            // Remove keys after enumeration
            foreach (var key in keysToRemove)
            {
                m_HideTimers.Remove(key);
                m_PlayerEffectKeys.Remove(key);
            }
        }

        private void LoadConfiguration()
        {
            m_Config = new TargetHealthDisplayConfig();
            
            try
            {
                var configPath = System.IO.Path.Combine(System.IO.Directory.GetCurrentDirectory(), "config.yaml");
                if (System.IO.File.Exists(configPath))
                {
                    var yaml = new YamlDotNet.Serialization.DeserializerBuilder().Build();
                    var config = yaml.Deserialize<TargetHealthDisplayConfig>(System.IO.File.ReadAllText(configPath));
                    if (config != null)
                    {
                        m_Config = config;
                    }
                }
            }
            catch (Exception ex)
            {
                m_Logger.LogWarning($"Failed to load configuration: {ex.Message}");
            }

            SaveConfiguration();
        }

        private void SaveConfiguration()
        {
            try
            {
                var configPath = System.IO.Path.Combine(System.IO.Directory.GetCurrentDirectory(), "config.yaml");
                var yaml = new YamlDotNet.Serialization.SerializerBuilder().Build();
                var yamlContent = yaml.Serialize(m_Config);
                System.IO.File.WriteAllText(configPath, yamlContent);
            }
            catch (Exception ex)
            {
                m_Logger.LogWarning($"Failed to save configuration: {ex.Message}");
            }
        }

        private void OnPlayerDamageRequested(ref DamagePlayerParameters parameters, ref bool shouldAllow)
        {
            try
            {
                m_Logger.LogInformation("[TargetHealth] PLAYER DAMAGE EVENT TRIGGERED!");
                m_Logger.LogInformation($"[TargetHealth] Damage parameters - Player: {parameters.player?.channel?.owner?.playerID?.steamID}, Damage: {parameters.damage}");
            }
            catch (Exception ex)
            {
                m_Logger.LogError($"[TargetHealth] Error in player damage event: {ex.Message}");
            }
        }

        private void OnZombieDamageRequested(ref DamageZombieParameters parameters, ref bool shouldAllow)
        {
            try
            {
                m_Logger.LogInformation("[TargetHealth] ZOMBIE DAMAGE EVENT TRIGGERED!");
                m_Logger.LogInformation($"[TargetHealth] Damage parameters - Damager: [instigator], Zombie: [zombie], Damage: {parameters.damage}");

                // Try to get the player who damaged the zombie
                var player = parameters.instigator as Player;
                if (player == null)
                {
                    m_Logger.LogDebug("[TargetHealth] Zombie damaged by non-player source");
                    return;
                }

                m_Logger.LogInformation($"[TargetHealth] Player {player.channel.owner.playerID.steamID} damaged zombie for {parameters.damage} damage");

                // Get real zombie health - try direct field access like in Animal class
                float health = 100f; // Default fallback
                float maxHealth = 100f;
                string targetName = "";
                
                if (parameters.zombie != null)
                {
                    try
                    {
                        // Log zombie type for debugging
                        m_Logger.LogInformation($"[TargetHealth] Zombie type: {parameters.zombie.GetType().FullName}");
                        
                        // Try to get health field directly (like Animal.health)
                        var healthField = parameters.zombie.GetType().GetField("health", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                        if (healthField != null)
                        {
                            var healthValue = healthField.GetValue(parameters.zombie);
                            if (healthValue is ushort || healthValue is short || healthValue is int || healthValue is float)
                            {
                                health = Convert.ToSingle(healthValue);
                                m_Logger.LogInformation($"[TargetHealth] Current zombie health (field): {health}");
                            }
                        }
                        else
                        {
                            m_Logger.LogWarning("[TargetHealth] Could not find health field on zombie");
                        }
                        
                        // Try to get maxHealth field
                        var maxHealthField = parameters.zombie.GetType().GetField("maxHealth", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                        if (maxHealthField != null)
                        {
                            var maxHealthValue = maxHealthField.GetValue(parameters.zombie);
                            if (maxHealthValue is ushort || maxHealthValue is short || maxHealthValue is int || maxHealthValue is float)
                            {
                                maxHealth = Convert.ToSingle(maxHealthValue);
                                m_Logger.LogInformation($"[TargetHealth] Zombie max health: {maxHealth}");
                            }
                        }
                        
                        // Try to get zombie type/name
                        var typeField = parameters.zombie.GetType().GetField("type");
                        if (typeField != null)
                        {
                            var zombieType = typeField.GetValue(parameters.zombie);
                            targetName = zombieType?.ToString() ?? "";
                            m_Logger.LogInformation($"[TargetHealth] Zombie type: {targetName}");
                        }
                    }
                    catch (Exception ex)
                    {
                        m_Logger.LogError($"[TargetHealth] Error getting zombie info: {ex.Message}");
                    }
                }
                else
                {
                    m_Logger.LogWarning("[TargetHealth] Zombie parameter is null!");
                }

                // Calculate health AFTER damage
                float healthAfterDamage = health - parameters.damage;
                if (healthAfterDamage < 0) healthAfterDamage = 0;
                
                m_Logger.LogInformation($"[TargetHealth] Health calculation: {health} - {parameters.damage} = {healthAfterDamage}");

                // Format effect text - use pipe format for /effectUI command style
                string effectText = $"Zombie|{healthAfterDamage}|{targetName}";
                
                m_Logger.LogInformation($"[TargetHealth] Displaying: Type=Zombie, Health={healthAfterDamage}, Name={targetName}, EffectText='{effectText}'");

                // Send effect to attacker
                ShowEffect(player.channel.owner, effectText);
                
                // Set hide timer for this player
                m_HideTimers[player.channel.owner] = m_Config.HideDelay;
            }
            catch (Exception ex)
            {
                m_Logger.LogError($"[TargetHealth] Error in zombie damage event: {ex.Message}");
            }
        }

        private void ShowEffect(SteamPlayer player, string text)
        {
            try
            {
                var transportConnection = Provider.findTransportConnection(player.playerID.steamID);
                
                m_Logger.LogInformation($"[TargetHealth] Sending/updating effect: EffectId={m_Config.EffectId}, Text='{text}'");
                
                // Parse the text and send as parameters like /effectUI command
                // Format: Zombie|100| -> split by | and send as parameters
                string[] parts = text.Split('|');
                
                // Check if player already has effects
                if (m_PlayerEffectKeys.ContainsKey(player) && m_PlayerEffectKeys[player].Count > 0)
                {
                    // Update existing effect (use the last created effect key)
                    var existingEffectKey = m_PlayerEffectKeys[player][m_PlayerEffectKeys[player].Count - 1];
                    
                    if (parts.Length >= 3)
                    {
                        EffectManager.sendUIEffect(m_Config.EffectId, existingEffectKey, transportConnection, true, parts[0], parts[1], parts[2]);
                        m_Logger.LogInformation($"[TargetHealth] Updated existing effect with parameters: {parts[0]}, {parts[1]}, {parts[2]}, Key: {existingEffectKey}");
                    }
                    else if (parts.Length == 2)
                    {
                        EffectManager.sendUIEffect(m_Config.EffectId, existingEffectKey, transportConnection, true, parts[0], parts[1]);
                        m_Logger.LogInformation($"[TargetHealth] Updated existing effect with parameters: {parts[0]}, {parts[1]}, Key: {existingEffectKey}");
                    }
                    else if (parts.Length == 1)
                    {
                        EffectManager.sendUIEffect(m_Config.EffectId, existingEffectKey, transportConnection, true, parts[0]);
                        m_Logger.LogInformation($"[TargetHealth] Updated existing effect with parameter: {parts[0]}, Key: {existingEffectKey}");
                    }
                    else
                    {
                        // Fallback to original method
                        EffectManager.sendUIEffect(m_Config.EffectId, existingEffectKey, transportConnection, true);
                        m_Logger.LogInformation($"[TargetHealth] Updated existing effect without parameters, Key: {existingEffectKey}");
                    }
                }
                else
                {
                    // Create new effect
                    var currentEffectKey = m_NextEffectKey++;
                    
                    // Store this effect key for the player
                    if (!m_PlayerEffectKeys.ContainsKey(player))
                    {
                        m_PlayerEffectKeys[player] = new List<short>();
                    }
                    m_PlayerEffectKeys[player].Add(currentEffectKey);
                    
                    if (parts.Length >= 3)
                    {
                        EffectManager.sendUIEffect(m_Config.EffectId, currentEffectKey, transportConnection, true, parts[0], parts[1], parts[2]);
                        m_Logger.LogInformation($"[TargetHealth] Sent new effect with parameters: {parts[0]}, {parts[1]}, {parts[2]}, Key: {currentEffectKey}");
                    }
                    else if (parts.Length == 2)
                    {
                        EffectManager.sendUIEffect(m_Config.EffectId, currentEffectKey, transportConnection, true, parts[0], parts[1]);
                        m_Logger.LogInformation($"[TargetHealth] Sent new effect with parameters: {parts[0]}, {parts[1]}, Key: {currentEffectKey}");
                    }
                    else if (parts.Length == 1)
                    {
                        EffectManager.sendUIEffect(m_Config.EffectId, currentEffectKey, transportConnection, true, parts[0]);
                        m_Logger.LogInformation($"[TargetHealth] Sent new effect with parameter: {parts[0]}, Key: {currentEffectKey}");
                    }
                    else
                    {
                        // Fallback to original method
                        EffectManager.sendUIEffect(m_Config.EffectId, currentEffectKey, transportConnection, true);
                        m_Logger.LogInformation($"[TargetHealth] Sent new effect without parameters, Key: {currentEffectKey}");
                    }
                }
                
                // Reset the hide timer (or create new one)
                m_HideTimers[player] = m_Config.HideDelay;
                m_Logger.LogInformation($"[TargetHealth] Reset hide timer to {m_Config.HideDelay} seconds, total effects: {(m_PlayerEffectKeys.ContainsKey(player) ? m_PlayerEffectKeys[player].Count : 0)}");
            }
            catch (Exception ex)
            {
                m_Logger.LogError($"[TargetHealth] Error showing effect: {ex.Message}");
            }
        }
    }
}
