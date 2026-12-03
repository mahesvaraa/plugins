#nullable enable
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using Cysharp.Threading.Tasks;
using Newtonsoft.Json;
using Microsoft.Extensions.Configuration;
using OpenMod.API.Plugins;
using Microsoft.Extensions.Logging;
using OpenMod.API.Ioc;
using Microsoft.Extensions.DependencyInjection;
using UEssentialsOpenMod.Modules.Kit.Configuration;
using KitModel = UEssentialsOpenMod.Modules.Kit.Models.Kit;

namespace UEssentialsOpenMod.Modules.Kit.Models
{
    [PluginServiceImplementation(Lifetime = ServiceLifetime.Singleton)]
    public class CooldownData : ICooldownData
    {
        private readonly object m_Lock = new object();
        public ConcurrentDictionary<ulong, PlayerCooldown> PlayerCooldowns { get; set; } = new ConcurrentDictionary<ulong, PlayerCooldown>();

        private readonly ILogger<CooldownData> m_Logger;
        private readonly IConfiguration m_Configuration;
        private readonly string m_FilePath;

        public CooldownData(ILogger<CooldownData> logger, IConfiguration configuration, IPluginAccessor<UEssentialsOpenModPlugin> pluginAccessor)
        {
            m_Logger = logger;
            m_Configuration = configuration;
            var plugin = pluginAccessor.Instance;
            if (plugin != null)
            {
                m_FilePath = Path.Combine(plugin.WorkingDirectory, "data", "kit_cooldowns.json");
            }
            else
            {
                m_FilePath = Path.Combine(Environment.CurrentDirectory, "plugins", "UEssentialsOpenMod", "data", "kit_cooldowns.json");
            }
        }

        public UniTask LoadAsync()
        {
            if (!File.Exists(m_FilePath))
            {
                PlayerCooldowns = new ConcurrentDictionary<ulong, PlayerCooldown>();
                return UniTask.CompletedTask;
            }

            try
            {
                var json = File.ReadAllText(m_FilePath);
                var data = JsonConvert.DeserializeObject<Dictionary<ulong, PlayerCooldown>>(json) ?? new Dictionary<ulong, PlayerCooldown>();
                PlayerCooldowns = new ConcurrentDictionary<ulong, PlayerCooldown>(data);
                m_Logger.LogInformation("Kit cooldowns loaded successfully.");
            }
            catch (Exception ex)
            {
                m_Logger.LogError(ex, "Failed to load kit cooldowns.");
                PlayerCooldowns = new ConcurrentDictionary<ulong, PlayerCooldown>();
            }
            return UniTask.CompletedTask;
        }

        public async UniTask SaveAsync()
        {
            try
            {
                var json = JsonConvert.SerializeObject(PlayerCooldowns, Formatting.Indented);
                await File.WriteAllTextAsync(m_FilePath, json);
            }
            catch (Exception ex)
            {
                m_Logger.LogError(ex, "Failed to save kit cooldowns.");
            }
        }

        public void ClearExpiredCooldowns(ulong playerId, KitModel kit)
        {
            if (!PlayerCooldowns.TryGetValue(playerId, out var playerCooldown))
            {
                return;
            }

            var config = m_Configuration.Get<KitConfiguration>();
            uint globalCooldown = config?.GlobalCooldown ?? 0;

            bool changed = false;

            // Clear global cooldown if expired
            if (playerCooldown.Global.HasValue && playerCooldown.Global.Value.AddSeconds(globalCooldown) < DateTime.Now)
            {
                playerCooldown.Global = null;
                changed = true;
            }

            // Clear kit specific cooldown if expired
            if (playerCooldown.Kits.TryGetValue(kit.Name.ToLowerInvariant(), out var kitCooldown))
            {
                if (kitCooldown.AddSeconds(kit.Cooldown) < DateTime.Now)
                {
                    playerCooldown.Kits.TryRemove(kit.Name.ToLowerInvariant(), out _);
                    changed = true;
                }
            }

            if (changed)
            {
                // Remove player entry if no cooldowns remain
                if (!playerCooldown.Global.HasValue && playerCooldown.Kits.IsEmpty)
                {
                    PlayerCooldowns.TryRemove(playerId, out _);
                }
            }
        }
    }

    public class PlayerCooldown
    {
        public ConcurrentDictionary<string, DateTime> Kits { get; set; } = new ConcurrentDictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);
        public DateTime? Global { get; set; }
    }
}