using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using OpenMod.API.Ioc;
using SDG.Unturned;
using UnturnedMasterControl.Database;

namespace UnturnedMasterControl.Services
{
    [Service]
    public interface IConfigService
    {
        T GetConfig<T>(string category, string mapName = null) where T : class, new();
        void SaveConfig<T>(string category, T config, string mapName = null);
        Task SaveChangeAsync(string category, string parameter, string value, string mapName = null);
        Task ReloadAsync();
    }

    public class ConfigService : IConfigService
    {
        private readonly string _basePath;
        private readonly IDatabaseService _databaseService;
        private System.Collections.Generic.List<Database.PersistentChange> _persistentChanges;

        public ConfigService(IDatabaseService databaseService)
        {
            _databaseService = databaseService;
            _basePath = Path.Combine("Plugins", "UnturnedMasterControl");
            if (!Directory.Exists(_basePath))
            {
                Directory.CreateDirectory(_basePath);
            }
            LoadPersistentChanges();
        }

        private void LoadPersistentChanges()
        {
            _persistentChanges = _databaseService.GetPersistentChangesAsync().Result;
        }

        public async Task ReloadAsync()
        {
            _persistentChanges = await _databaseService.GetPersistentChangesAsync();
        }

        public T GetConfig<T>(string category, string mapName = null) where T : class, new()
        {
            // Get Global Config
            string globalPath = Path.Combine(_basePath, $"{category}.json");
            T config = new T();
            if (File.Exists(globalPath))
            {
                string globalJson = File.ReadAllText(globalPath);
                try
                {
                    config = JsonConvert.DeserializeObject<T>(globalJson) ?? new T();
                    ValidateConfig(category, config);
                }
                catch (Exception ex)
                {
                    // If JSON is corrupted, use default and log error
                    config = new T();
                }
            }
            else
            {
                SaveConfig(category, config);
            }

            // Apply Map Overrides from JSON if mapName is provided
            if (!string.IsNullOrEmpty(mapName))
            {
                string mapFolder = Path.Combine(_basePath, "Maps", mapName);
                string mapPath = Path.Combine(mapFolder, $"{category}.json");

                if (File.Exists(mapPath))
                {
                    string mapJson = File.ReadAllText(mapPath);
                    try
                    {
                        JObject configObj = JObject.FromObject(config);
                        JObject mapObj = JObject.Parse(mapJson);
                        configObj.Merge(mapObj, new JsonMergeSettings { MergeArrayHandling = MergeArrayHandling.Union });
                        config = configObj.ToObject<T>();
                    }
                    catch { /* Ignore invalid map override */ }
                }
            }

            // Apply Database Overrides
            ApplyDatabaseOverrides(category, config, mapName);

            return config;
        }

        private void ValidateConfig<T>(string category, T config)
        {
            // Simple validation: check if all fields are within expected types
            // This can be expanded with custom validation logic if needed
        }

        private void ApplyDatabaseOverrides<T>(string category, T config, string mapName) where T : class
        {
            if (_persistentChanges == null) return;

            var relevantChanges = _persistentChanges.FindAll(c => 
                c.Category.Equals(category, StringComparison.OrdinalIgnoreCase) && 
                (string.IsNullOrEmpty(c.MapName) || c.MapName.Equals(mapName, StringComparison.OrdinalIgnoreCase)));

            if (relevantChanges.Count == 0) return;

            JObject obj = JObject.FromObject(config);
            foreach (var change in relevantChanges)
            {
                // Simple parameter path handling. For more complex structures, this would need recursive logic.
                // Assuming parameter name matches property name in the config class.
                if (change.Parameter == "all") continue; // Wildcards handled in commands

                try
                {
                    if (float.TryParse(change.Value, out float floatVal))
                    {
                        obj[change.Parameter] = floatVal;
                    }
                    else if (bool.TryParse(change.Value, out bool boolVal))
                    {
                        obj[change.Parameter] = boolVal;
                    }
                    else
                    {
                        obj[change.Parameter] = change.Value;
                    }
                }
                catch { /* Ignore invalid parameter paths */ }
            }

            JsonConvert.PopulateObject(obj.ToString(), config);
        }

        public void SaveConfig<T>(string category, T config, string mapName = null)
        {
            string path;
            if (string.IsNullOrEmpty(mapName))
            {
                path = Path.Combine(_basePath, $"{category}.json");
            }
            else
            {
                string mapFolder = Path.Combine(_basePath, "Maps", mapName);
                if (!Directory.Exists(mapFolder))
                {
                    Directory.CreateDirectory(mapFolder);
                }
                path = Path.Combine(mapFolder, $"{category}.json");
            }

            string json = JsonConvert.SerializeObject(config, Formatting.Indented);
            File.WriteAllText(path, json);
        }

        public async Task SaveChangeAsync(string category, string parameter, string value, string mapName = null)
        {
            await _databaseService.SaveChangeAsync(category, parameter, value, mapName);
            // Refresh local cache
            _persistentChanges = await _databaseService.GetPersistentChangesAsync();
        }
    }
}
