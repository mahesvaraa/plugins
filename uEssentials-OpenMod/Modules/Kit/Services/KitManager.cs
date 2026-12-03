#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using OpenMod.API.Plugins;
using OpenMod.API.Ioc;
using OpenMod.API.Permissions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using UEssentialsOpenMod.Modules.Kit.Configuration;
using UEssentialsOpenMod.Modules.Kit.Models;
using OpenMod.Unturned.Users;
using OpenMod.API.Eventing;
using OpenMod.Unturned.Players.Life.Events;
using UEssentialsOpenMod.Services;
using UEssentialsOpenMod.Configuration;
using KitData = UEssentialsOpenMod.Modules.Kit.Models.Kit;

namespace UEssentialsOpenMod.Modules.Kit.Services
{
    [PluginServiceImplementation(Lifetime = ServiceLifetime.Singleton)]
    public class KitManager : IKitManager, IDisposable
    {
        private readonly ILogger<KitManager> m_Logger;
        private readonly IConfiguration m_Configuration;
        private readonly IOpenModPlugin m_Plugin;
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;
        private readonly IEventBus m_EventBus;
        private readonly IWebResourceManager m_WebResourceManager;
        private readonly ICooldownData m_CooldownData;
        private readonly IPermissionRegistry m_PermissionRegistry;
        private readonly string m_FilePath;

        private readonly object m_Lock = new object();
        private Dictionary<string, KitData> m_Kits = new Dictionary<string, KitData>(StringComparer.OrdinalIgnoreCase);
        private IDisposable? m_DeathEventSubscription;

        public IReadOnlyCollection<KitData> Kits
        {
            get
            {
                lock (m_Lock)
                {
                    return m_Kits.Values.ToList().AsReadOnly();
                }
            }
        }

        public KitManager(
            ILogger<KitManager> logger,
            IConfiguration configuration,
            IOpenModPlugin plugin,
            IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer,
            IEventBus eventBus,
            IWebResourceManager webResourceManager,
            ICooldownData cooldownData,
            IPermissionRegistry permissionRegistry)
        {
            m_Logger = logger;
            m_Configuration = configuration;
            m_Plugin = plugin;
            m_StringLocalizer = stringLocalizer;
            m_EventBus = eventBus;
            m_WebResourceManager = webResourceManager;
            m_CooldownData = cooldownData;
            m_PermissionRegistry = permissionRegistry;
            m_FilePath = Path.Combine(m_Plugin.WorkingDirectory, "data", "kits.json");

            m_DeathEventSubscription = m_EventBus.Subscribe<UnturnedPlayerDeathEvent>(m_Plugin, (sp, sender, @event) =>
            {
                var config = m_Configuration.Get<UEssentialsConfiguration>();
                if (config?.Kit.ResetGlobalCooldownWhenDie == true)
                {
                    ResetCooldowns(@event.Player.SteamId.m_SteamID);
                }
                return Task.CompletedTask;
            });
        }

        public async Task LoadAsync()
        {
            string? json = null;
            var config = m_Configuration.Get<UEssentialsConfiguration>();
            if (config == null) return;

            var webResourceName = config.WebResources.KitConfigName;

            if (!string.IsNullOrEmpty(webResourceName) && m_WebResourceManager.LoadedResources.TryGetValue(webResourceName, out var webJson))
            {
                json = webJson;
                m_Logger.LogInformation($"Loaded kits from web resource: {webResourceName}");
            }
            else if (File.Exists(m_FilePath))
            {
                json = await File.ReadAllTextAsync(m_FilePath);
                m_Logger.LogInformation($"Loaded kits from local file: {m_FilePath}");
            }

            if (json != null)
            {
                try
                {
                    Dictionary<string, KitData>? kits = null;
                    
                    // Try to deserialize as KitSaveData (wrapped)
                    var data = Newtonsoft.Json.JsonConvert.DeserializeObject<KitSaveData>(json);
                    if (data != null && data.Kits != null && data.Kits.Count > 0)
                    {
                        kits = data.Kits;
                    }
                    else
                    {
                        // Try to deserialize as direct dictionary (unwrapped, RocketMod style)
                        kits = Newtonsoft.Json.JsonConvert.DeserializeObject<Dictionary<string, KitData>>(json);
                    }

                    if (kits != null)
                    {
                        lock (m_Lock)
                        {
                            m_Kits = new Dictionary<string, KitData>(kits, StringComparer.OrdinalIgnoreCase);
                            foreach (var kit in m_Kits.Values)
                            {
                                RegisterKitPermission(kit);
                            }
                        }
                        m_Logger.LogInformation($"Successfully loaded {m_Kits.Count} kits.");
                    }
                }
                catch (Exception ex)
                {
                    m_Logger.LogError(ex, "Failed to deserialize kits.json");
                }
            }
            else
            {
                m_Logger.LogWarning("No kits found to load.");
            }

            // Also load from configuration if present
            var kitConfig = m_Configuration.Get<KitConfiguration>();
            if (kitConfig?.Kits != null)
            {
                lock (m_Lock)
                {
                    foreach (var kit in kitConfig.Kits)
                    {
                        if (!m_Kits.ContainsKey(kit.Key))
                        {
                            m_Kits[kit.Key] = kit.Value;
                            RegisterKitPermission(kit.Value);
                        }
                    }
                }
            }

            await m_CooldownData.LoadAsync();
        }

        public async Task SaveAsync()
        {
            try
            {
                KitSaveData data;
                lock (m_Lock)
                {
                    data = new KitSaveData { Kits = new Dictionary<string, KitData>(m_Kits, StringComparer.OrdinalIgnoreCase) };
                }
                string json = Newtonsoft.Json.JsonConvert.SerializeObject(data, Newtonsoft.Json.Formatting.Indented);
                await File.WriteAllTextAsync(m_FilePath, json);
            }
            catch (Exception ex)
            {
                m_Logger.LogError(ex, "Failed to save kits.json");
            }
        }

        public bool Contains(string kitName)
        {
            lock (m_Lock)
            {
                return m_Kits.ContainsKey(kitName);
            }
        }

        public KitData? GetByName(string kitName)
        {
            lock (m_Lock)
            {
                return m_Kits.TryGetValue(kitName, out var kit) ? kit : null;
            }
        }

        public void Add(KitData kit)
        {
            if (kit == null || string.IsNullOrEmpty(kit.Name)) return;
            lock (m_Lock)
            {
                m_Kits[kit.Name] = kit;
                RegisterKitPermission(kit);
            }
        }

        private void RegisterKitPermission(KitData kit)
        {
            string permission = string.IsNullOrEmpty(kit.Permission) ? $"uessentials.kit.{kit.Name}" : kit.Permission;
            m_PermissionRegistry.RegisterPermission(m_Plugin, permission, $"Permission to use kit {kit.Name}");
        }

        public bool Delete(string kitName)
        {
            lock (m_Lock)
            {
                return m_Kits.Remove(kitName);
            }
        }

        public DateTime GetCooldown(ulong steamId, string kitName)
        {
            if (m_CooldownData.PlayerCooldowns.TryGetValue(steamId, out var playerCooldown))
            {
                if (playerCooldown.Kits.TryGetValue(kitName, out var expiry))
                {
                    return expiry;
                }
                
                if (kitName.Equals("global", StringComparison.OrdinalIgnoreCase) && playerCooldown.Global.HasValue)
                {
                    return playerCooldown.Global.Value;
                }
            }
            return DateTime.MinValue;
        }

        public void SetCooldown(ulong steamId, string kitName, DateTime expiry)
        {
            var playerCooldown = m_CooldownData.PlayerCooldowns.GetOrAdd(steamId, _ => new PlayerCooldown());

            if (kitName.Equals("global", StringComparison.OrdinalIgnoreCase))
            {
                playerCooldown.Global = expiry;
            }
            else
            {
                playerCooldown.Kits[kitName] = expiry;
            }
            
            UniTask.Void(async () => await m_CooldownData.SaveAsync());
        }

        private void ResetCooldowns(ulong steamId)
        {
            m_CooldownData.PlayerCooldowns.TryRemove(steamId, out _);
            UniTask.Void(async () => await m_CooldownData.SaveAsync());
        }

        public void Dispose()
        {
            m_DeathEventSubscription?.Dispose();
        }

        private class KitSaveData
        {
            public Dictionary<string, KitData> Kits { get; set; } = new Dictionary<string, KitData>(StringComparer.OrdinalIgnoreCase);
        }
    }
}
