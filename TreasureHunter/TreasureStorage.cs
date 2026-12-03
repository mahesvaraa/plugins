using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OpenMod.API.Ioc;

namespace TreasureHunter
{
    [Service]
    public interface ITreasureStorage
    {
        Task LoadAsync(string workingDirectory);
        Task SaveAsync();
        List<TreasurePoint> GetTreasures();
        void AddTreasure(TreasurePoint treasure);
        void RemoveTreasure(string id);
        void ClearTreasures();
    }

    [PluginServiceImplementation(Lifetime = ServiceLifetime.Singleton)]
    public class TreasureStorage : ITreasureStorage
    {
        private string m_FilePath;
        private readonly ILogger<TreasureStorage> m_Logger;
        private TreasureData m_Data;
        private readonly object m_Lock = new object();

        public TreasureStorage(ILogger<TreasureStorage> logger)
        {
            m_Logger = logger;
            m_Data = new TreasureData();
        }

        public async Task LoadAsync(string workingDirectory)
        {
            m_FilePath = Path.Combine(workingDirectory, "treasures.json");
            
            if (!File.Exists(m_FilePath))
            {
                m_Data = new TreasureData();
                return;
            }

            try
            {
                string json = await File.ReadAllTextAsync(m_FilePath);
                var data = JsonUtility.FromJson<TreasureData>(json);
                lock (m_Lock)
                {
                    m_Data = data ?? new TreasureData();
                }
                m_Logger.LogInformation($"Loaded {m_Data.Treasures.Count} treasure points.");
            }
            catch (System.Exception ex)
            {
                m_Logger.LogError(ex, "Failed to load treasure data.");
                m_Data = new TreasureData();
            }
        }

        public async Task SaveAsync()
        {
            if (string.IsNullOrEmpty(m_FilePath)) return;

            try
            {
                string json;
                lock (m_Lock)
                {
                    json = JsonUtility.ToJson(m_Data, true);
                }
                await File.WriteAllTextAsync(m_FilePath, json);
            }
            catch (System.Exception ex)
            {
                m_Logger.LogError(ex, "Failed to save treasure data.");
            }
        }

        public List<TreasurePoint> GetTreasures()
        {
            lock (m_Lock)
            {
                return new List<TreasurePoint>(m_Data.Treasures);
            }
        }

        public void AddTreasure(TreasurePoint treasure)
        {
            lock (m_Lock)
            {
                m_Data.Treasures.Add(treasure);
            }
        }

        public void RemoveTreasure(string id)
        {
            lock (m_Lock)
            {
                m_Data.Treasures.RemoveAll(t => t.Id == id);
            }
        }

        public void ClearTreasures()
        {
            lock (m_Lock)
            {
                m_Data.Treasures.Clear();
            }
        }
    }
}
