#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OpenMod.API.Ioc;
using UEssentialsOpenMod.Services;
using UEssentialsOpenMod.Configuration;

namespace UEssentialsOpenMod
{
    [PluginServiceImplementation(Lifetime = ServiceLifetime.Singleton)]
    public class HomeStorage : IHomeStorage
    {
        private readonly string FilePath;
        private Dictionary<ulong, Vector3> _homes;
        private readonly IWebResourceManager m_WebResourceManager;
        private readonly IConfiguration m_Configuration;
        private readonly ILogger<HomeStorage> m_Logger;
        private readonly object m_Lock = new object();

        public HomeStorage(IWebResourceManager webResourceManager, IConfiguration configuration, ILogger<HomeStorage> logger, OpenMod.API.Plugins.IOpenModPlugin plugin)
        {
            m_WebResourceManager = webResourceManager;
            m_Configuration = configuration;
            m_Logger = logger;
            FilePath = Path.Combine(plugin.WorkingDirectory, "data", "homes.json");
            _homes = new Dictionary<ulong, Vector3>();
        }

        public async Task LoadAsync()
        {
            string? json = null;
            var config = m_Configuration.Get<UEssentialsConfiguration>();
            if (config == null) return;
            var webResourceName = config.WebResources.HomeConfigName;

            if (!string.IsNullOrEmpty(webResourceName) && m_WebResourceManager.LoadedResources.TryGetValue(webResourceName, out var webJson))
            {
                json = webJson;
                m_Logger.LogInformation($"Loaded homes from web resource: {webResourceName}");
            }
            else if (File.Exists(FilePath))
            {
                json = await File.ReadAllTextAsync(FilePath);
                m_Logger.LogInformation($"Loaded homes from local file: {FilePath}");
            }

            if (json != null)
            {
                var dict = JsonUtility.FromJson<HomeData>(json);
                if (dict != null && dict.Homes != null)
                {
                    lock (m_Lock)
                    {
                        _homes = dict.Homes;
                    }
                }
            }
        }

        public async Task SaveAsync()
        {
            string json;
            lock (m_Lock)
            {
                var data = new HomeData { Homes = _homes };
                json = JsonUtility.ToJson(data);
            }
            await File.WriteAllTextAsync(FilePath, json);
        }

        public Vector3? GetHome(ulong steamId)
        {
            lock (m_Lock)
            {
                if (_homes.TryGetValue(steamId, out var pos))
                    return pos;
                return null;
            }
        }

        public void SetHome(ulong steamId, Vector3 position)
        {
            lock (m_Lock)
            {
                _homes[steamId] = position;
            }
        }

        public bool DeleteHome(ulong steamId)
        {
            lock (m_Lock)
            {
                return _homes.Remove(steamId);
            }
        }

        [Serializable]
        private class HomeData
        {
            public Dictionary<ulong, Vector3> Homes = new Dictionary<ulong, Vector3>();
        }
    }
}