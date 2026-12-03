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
using OpenMod.API.Plugins;

namespace UEssentialsOpenMod.Services
{
    [PluginServiceImplementation(Lifetime = ServiceLifetime.Singleton)]
    public class ChatColorService : IChatColorService
    {
        private readonly string FilePath;
        private Dictionary<ulong, string> _colors;
        private readonly ILogger<ChatColorService> m_Logger;
        private readonly object m_Lock = new object();

        public ChatColorService(ILogger<ChatColorService> logger, IOpenModPlugin plugin)
        {
            m_Logger = logger;
            FilePath = Path.Combine(plugin.WorkingDirectory, "data", "chatcolors.json");
            _colors = new Dictionary<ulong, string>();
            
            // Ensure directory exists
            string? dir = Path.GetDirectoryName(FilePath);
            if (dir != null && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }
        }

        public async Task LoadAsync()
        {
            if (File.Exists(FilePath))
            {
                try
                {
                    string json = await File.ReadAllTextAsync(FilePath);
                    var data = JsonUtility.FromJson<ColorData>(json);
                    if (data != null && data.Colors != null)
                    {
                        lock (m_Lock)
                        {
                            _colors = new Dictionary<ulong, string>();
                            foreach (var item in data.Colors)
                            {
                                _colors[item.SteamId] = item.Hex;
                            }
                        }
                        m_Logger.LogInformation($"Loaded {_colors.Count} chat colors from {FilePath}");
                    }
                }
                catch (Exception ex)
                {
                    m_Logger.LogError(ex, "Failed to load chat colors");
                }
            }
        }

        public async Task SaveAsync()
        {
            try
            {
                string json;
                lock (m_Lock)
                {
                    var data = new ColorData();
                    foreach (var kvp in _colors)
                    {
                        data.Colors.Add(new ColorEntry { SteamId = kvp.Key, Hex = kvp.Value });
                    }
                    json = JsonUtility.ToJson(data);
                }
                await File.WriteAllTextAsync(FilePath, json);
            }
            catch (Exception ex)
            {
                m_Logger.LogError(ex, "Failed to save chat colors");
            }
        }

        public Color? GetColor(ulong steamId)
        {
            lock (m_Lock)
            {
                if (_colors.TryGetValue(steamId, out var hex))
                {
                    if (ColorUtility.TryParseHtmlString(hex, out var color))
                    {
                        return color;
                    }
                }
                return null;
            }
        }

        public void SetColor(ulong steamId, Color color)
        {
            string hex = "#" + ColorUtility.ToHtmlStringRGBA(color);
            lock (m_Lock)
            {
                _colors[steamId] = hex;
            }
            _ = SaveAsync(); // Fire and forget save
        }

        public bool RemoveColor(ulong steamId)
        {
            bool removed;
            lock (m_Lock)
            {
                removed = _colors.Remove(steamId);
            }
            if (removed)
            {
                _ = SaveAsync();
            }
            return removed;
        }

        [Serializable]
        private class ColorData
        {
            public List<ColorEntry> Colors = new List<ColorEntry>();
        }

        [Serializable]
        private class ColorEntry
        {
            public ulong SteamId;
            public string Hex = "";
        }
    }
}
