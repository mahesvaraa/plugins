using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OpenMod.API.Ioc;
using OpenMod.API.Plugins;
using OpenMod.Unturned.Players;
using SDG.Unturned;
using Newtonsoft.Json;

namespace UEssentialsOpenMod.Services
{
    [PluginServiceImplementation(Lifetime = ServiceLifetime.Singleton)]
    public class VehicleStorageService : IVehicleStorageService, IDisposable
    {
        private readonly IOpenModPlugin m_Plugin;
        private readonly ILogger<VehicleStorageService> m_Logger;
        private readonly string m_VehiclesDirectory;

        public VehicleStorageService(IOpenModPlugin plugin, ILogger<VehicleStorageService> logger)
        {
            m_Plugin = plugin;
            m_Logger = logger;
            m_VehiclesDirectory = Path.Combine(plugin.WorkingDirectory, "Data", "Vehicles");
            
            if (!Directory.Exists(m_VehiclesDirectory))
            {
                Directory.CreateDirectory(m_VehiclesDirectory);
            }
        }

        public async Task<List<StoredVehicleData>> GetStoredVehiclesAsync(string playerId)
        {
            var filePath = Path.Combine(m_VehiclesDirectory, $"{playerId}.json");
            if (!File.Exists(filePath))
            {
                return new List<StoredVehicleData>();
            }

            try
            {
                var json = await File.ReadAllTextAsync(filePath);
                return JsonConvert.DeserializeObject<List<StoredVehicleData>>(json) ?? new List<StoredVehicleData>();
            }
            catch (Exception ex)
            {
                m_Logger.LogError(ex, $"Error loading vehicles for player {playerId}");
                return new List<StoredVehicleData>();
            }
        }

        public async Task SaveVehiclesAsync(string playerId, List<StoredVehicleData> vehicles)
        {
            var filePath = Path.Combine(m_VehiclesDirectory, $"{playerId}.json");
            try
            {
                var json = JsonConvert.SerializeObject(vehicles, Formatting.Indented);
                await File.WriteAllTextAsync(filePath, json);
            }
            catch (Exception ex)
            {
                m_Logger.LogError(ex, $"Error saving vehicles for player {playerId}");
            }
        }

        public void Dispose()
        {
        }
    }

    [Service]
    public interface IVehicleStorageService
    {
        Task<List<StoredVehicleData>> GetStoredVehiclesAsync(string playerId);
        Task SaveVehiclesAsync(string playerId, List<StoredVehicleData> vehicles);
    }

    public class StoredVehicleData
    {
        public ushort AssetId { get; set; }
        public ushort Health { get; set; }
        public ushort Fuel { get; set; }
        public ushort BatteryCharge { get; set; }
        public bool HeadlightsOn { get; set; }
        public bool SirensOn { get; set; }
        public List<StoredVehicleItemData> TrunkItems { get; set; } = new List<StoredVehicleItemData>();
        public byte TrunkWidth { get; set; }
        public byte TrunkHeight { get; set; }
        public string? Name { get; set; }
        public DateTime StoredAt { get; set; }
    }

    public class StoredVehicleItemData
    {
        public ushort Id { get; set; }
        public byte Amount { get; set; }
        public byte Quality { get; set; }
        public byte[] State { get; set; } = new byte[0];
        public byte X { get; set; }
        public byte Y { get; set; }
        public byte Rot { get; set; }
    }
}
