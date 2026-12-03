using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using OpenMod.API.Ioc;
using OpenMod.API.Plugins;
using OpenMod.API.Prioritization;

namespace UEssentialsOpenMod.Services
{
    public class MuteData
    {
        public string PlayerId { get; set; } = string.Empty;
        public DateTime? EndTime { get; set; }
        public string Reason { get; set; } = string.Empty;

        [JsonIgnore]
        public bool IsPermanent => EndTime == null;

        [JsonIgnore]
        public bool IsExpired => EndTime.HasValue && DateTime.Now > EndTime.Value;
    }

    [Service]
    public interface IMuteService
    {
        Task MuteAsync(string playerId, TimeSpan? duration, string reason);
        Task UnmuteAsync(string playerId);
        Task<MuteData?> GetMuteAsync(string playerId);
        Task<bool> IsMutedAsync(string playerId);
    }

    [ServiceImplementation(Priority = Priority.Lowest)]
    public class MuteService : IMuteService
    {
        private readonly string m_DataPath;
        private readonly ILogger<MuteService> m_Logger;
        private Dictionary<string, MuteData> m_Mutes;
        private readonly object m_Lock = new object();

        public MuteService(IPluginAccessor<UEssentialsOpenModPlugin> pluginAccessor, ILogger<MuteService> logger)
        {
            m_Logger = logger;
            var plugin = pluginAccessor.Instance;
            if (plugin == null)
            {
                // Fallback to current directory if plugin instance is not yet available during IoC container build
                m_DataPath = Path.Combine(Directory.GetCurrentDirectory(), "plugins", "UEssentialsOpenMod", "mutes.json");
            }
            else
            {
                m_DataPath = Path.Combine(plugin.WorkingDirectory, "mutes.json");
            }
            m_Mutes = new Dictionary<string, MuteData>();
            LoadMutes();
        }

        private void LoadMutes()
        {
            if (!File.Exists(m_DataPath))
            {
                m_Mutes = new Dictionary<string, MuteData>();
                return;
            }

            try
            {
                string json = File.ReadAllText(m_DataPath);
                m_Mutes = JsonConvert.DeserializeObject<Dictionary<string, MuteData>>(json) ?? new Dictionary<string, MuteData>();
                
                // Cleanup expired mutes
                bool changed = false;
                var toRemove = new List<string>();
                foreach (var mute in m_Mutes)
                {
                    if (mute.Value.IsExpired)
                    {
                        toRemove.Add(mute.Key);
                        changed = true;
                    }
                }
                foreach (var id in toRemove) m_Mutes.Remove(id);
                if (changed) SaveToFile();
            }
            catch (Exception ex)
            {
                m_Logger.LogError(ex, "Failed to load mutes.");
                m_Mutes = new Dictionary<string, MuteData>();
            }
        }

        private void SaveToFile()
        {
            try
            {
                string json = JsonConvert.SerializeObject(m_Mutes, Formatting.Indented);
                File.WriteAllText(m_DataPath, json);
            }
            catch (Exception ex)
            {
                m_Logger.LogError(ex, "Failed to save mutes.");
            }
        }

        public Task MuteAsync(string playerId, TimeSpan? duration, string reason)
        {
            lock (m_Lock)
            {
                m_Mutes[playerId] = new MuteData
                {
                    PlayerId = playerId,
                    EndTime = duration.HasValue ? DateTime.Now.Add(duration.Value) : null,
                    Reason = reason
                };
                SaveToFile();
            }
            return Task.CompletedTask;
        }

        public Task UnmuteAsync(string playerId)
        {
            lock (m_Lock)
            {
                if (m_Mutes.Remove(playerId))
                {
                    SaveToFile();
                }
            }
            return Task.CompletedTask;
        }

        public Task<MuteData?> GetMuteAsync(string playerId)
        {
            lock (m_Lock)
            {
                if (m_Mutes.TryGetValue(playerId, out var mute))
                {
                    if (mute.IsExpired)
                    {
                        m_Mutes.Remove(playerId);
                        SaveToFile();
                        return Task.FromResult<MuteData?>(null);
                    }
                    return Task.FromResult<MuteData?>(mute);
                }
            }
            return Task.FromResult<MuteData?>(null);
        }

        public async Task<bool> IsMutedAsync(string playerId)
        {
            var mute = await GetMuteAsync(playerId);
            return mute != null;
        }
    }
}
