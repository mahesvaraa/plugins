#nullable enable
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OpenMod.API.Eventing;
using OpenMod.API.Ioc;
using OpenMod.API.Plugins;
using Cysharp.Threading.Tasks;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UEssentialsOpenMod.Modules.Warp.Configuration;
using UEssentialsOpenMod.Modules.Warp.Models;
using UEssentialsOpenMod.Services;
using UEssentialsOpenMod.Configuration;
using UnityEngine;

namespace UEssentialsOpenMod.Modules.Warp.Services
{
    [PluginServiceImplementation(Lifetime = ServiceLifetime.Singleton)]
    public class WarpManager : IWarpManager
    {
        private readonly IConfiguration m_Configuration;
        private readonly ILogger<WarpManager> m_Logger;
        private readonly IEventBus m_EventBus;
        private readonly IWebResourceManager m_WebResourceManager;
        private readonly IOpenModPlugin m_Plugin;
        private readonly string m_FilePath;
        private readonly object m_Lock = new object();

        private Dictionary<string, WarpData> m_Warps = new Dictionary<string, WarpData>(StringComparer.OrdinalIgnoreCase);

        public WarpManager(
            IConfiguration configuration,
            ILogger<WarpManager> logger,
            IEventBus eventBus,
            IWebResourceManager webResourceManager,
            IOpenModPlugin plugin)
        {
            m_Configuration = configuration;
            m_Logger = logger;
            m_EventBus = eventBus;
            m_WebResourceManager = webResourceManager;
            m_Plugin = plugin;
            m_FilePath = Path.Combine(m_Plugin.WorkingDirectory, "data", "warps.json");
        }

        public IReadOnlyCollection<WarpData> Warps
        {
            get
            {
                lock (m_Lock)
                {
                    return m_Warps.Values.ToList().AsReadOnly();
                }
            }
        }

        public int Count
        {
            get
            {
                lock (m_Lock)
                {
                    return m_Warps.Count;
                }
            }
        }

        public async Task LoadWarpsAsync()
        {
            string? json = null;
            var config = m_Configuration.Get<UEssentialsConfiguration>();
            if (config == null) return;

            var webResourceName = config.WebResources.WarpConfigName;

            if (!string.IsNullOrEmpty(webResourceName) && m_WebResourceManager.LoadedResources.TryGetValue(webResourceName, out var webJson))
            {
                json = webJson;
                m_Logger.LogInformation($"Loaded warps from web resource: {webResourceName}");
            }
            else if (File.Exists(m_FilePath))
            {
                json = await File.ReadAllTextAsync(m_FilePath);
                m_Logger.LogInformation($"Loaded warps from local file: {m_FilePath}");
            }

            if (json != null)
            {
                try
                {
                    var data = Newtonsoft.Json.JsonConvert.DeserializeObject<WarpSaveData>(json);
                    if (data != null && data.Warps != null)
                    {
                        lock (m_Lock)
                        {
                            m_Warps = new Dictionary<string, WarpData>(data.Warps, StringComparer.OrdinalIgnoreCase);
                        }
                    }
                }
                catch (Exception ex)
                {
                    m_Logger.LogError(ex, "Failed to deserialize warps.json");
                }
            }

            // Also load from configuration if present
            var warpConfig = m_Configuration.Get<WarpConfiguration>();
            if (warpConfig?.Warps != null)
            {
                lock (m_Lock)
                {
                    foreach (var warp in warpConfig.Warps)
                    {
                        if (!m_Warps.ContainsKey(warp.Key))
                        {
                            m_Warps[warp.Key] = warp.Value;
                        }
                    }
                }
            }
        }

        public async Task SaveWarpsAsync()
        {
            try
            {
                string json;
                int count;
                lock (m_Lock)
                {
                    var data = new WarpSaveData { Warps = m_Warps };
                    json = Newtonsoft.Json.JsonConvert.SerializeObject(data, Newtonsoft.Json.Formatting.Indented);
                    count = m_Warps.Count;
                }
                await File.WriteAllTextAsync(m_FilePath, json);
                m_Logger.LogDebug($"Saved {count} warps to {m_FilePath}");
            }
            catch (Exception ex)
            {
                m_Logger.LogError(ex, "Failed to save warps.");
            }
        }

        public bool Contains(string warpName)
        {
            lock (m_Lock)
            {
                return m_Warps.ContainsKey(warpName.ToLowerInvariant());
            }
        }

        public void Add(WarpData warp)
        {
            lock (m_Lock)
            {
                m_Warps[warp.Name.ToLowerInvariant()] = warp;
            }
            UniTask.Void(async () => await SaveWarpsAsync());
        }

        public WarpData? GetByName(string warpName)
        {
            lock (m_Lock)
            {
                if (m_Warps.TryGetValue(warpName.ToLowerInvariant(), out var warp))
                {
                    return warp;
                }
                return null;
            }
        }

        public bool Delete(string warpName)
        {
            bool success;
            lock (m_Lock)
            {
                success = m_Warps.Remove(warpName.ToLowerInvariant());
            }
            if (success)
            {
                UniTask.Void(async () => await SaveWarpsAsync());
            }
            return success;
        }

        private class WarpSaveData
        {
            public Dictionary<string, WarpData> Warps { get; set; } = new Dictionary<string, WarpData>(StringComparer.OrdinalIgnoreCase);
        }
    }
}
