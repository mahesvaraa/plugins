using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OpenMod.API.Ioc;
using OpenMod.API.Plugins;

namespace RandomVaults
{
    [PluginServiceImplementation(Lifetime = ServiceLifetime.Singleton)]
    public class VaultStorage : IVaultStorage
    {
        private string m_FilePath;
        private readonly ILogger<VaultStorage> m_Logger;
        private VaultData m_Data;
        private readonly object m_Lock = new object();

        public VaultStorage(ILogger<VaultStorage> logger)
        {
            m_Logger = logger;
            m_Data = new VaultData();
        }

        public async Task LoadAsync(string workingDirectory)
        {
            m_FilePath = Path.Combine(workingDirectory, "vaults.json");

            if (!File.Exists(m_FilePath))
            {
                m_Data = new VaultData();
                return;
            }

            try
            {
                string json = await File.ReadAllTextAsync(m_FilePath);
                var data = JsonUtility.FromJson<VaultData>(json);
                lock (m_Lock)
                {
                    m_Data = data ?? new VaultData();
                }
                m_Logger.LogInformation($"Loaded {m_Data.Vaults.Count} vaults from data file.");
            }
            catch (System.Exception ex)
            {
                m_Logger.LogError(ex, "Failed to load vault data.");
                m_Data = new VaultData();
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
                
                string directory = Path.GetDirectoryName(m_FilePath);
                if (!Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                await File.WriteAllTextAsync(m_FilePath, json);
            }
            catch (System.Exception ex)
            {
                m_Logger.LogError(ex, "Failed to save vault data.");
            }
        }

        public List<VaultInfo> GetVaults()
        {
            lock (m_Lock)
            {
                return new List<VaultInfo>(m_Data.Vaults);
            }
        }

        public void AddVault(VaultInfo vault)
        {
            lock (m_Lock)
            {
                m_Data.Vaults.Add(vault);
            }
        }

        public void RemoveVault(uint instanceID)
        {
            lock (m_Lock)
            {
                m_Data.Vaults.RemoveAll(v => v.InstanceID == instanceID);
            }
        }

        public void ClearVaults()
        {
            lock (m_Lock)
            {
                m_Data.Vaults.Clear();
            }
        }
    }
}
