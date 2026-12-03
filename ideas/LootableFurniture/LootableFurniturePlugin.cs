using System;
using System.IO;
using Cysharp.Threading.Tasks;
using HarmonyLib;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using OpenMod.API.Plugins;
using OpenMod.Unturned.Plugins;
using UnityEngine;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

[assembly: PluginMetadata("LootableFurniture", DisplayName = "LootableFurniture", Author = "Danil")]

namespace LootableFurniture
{
    public class LootableFurniturePlugin : OpenModUnturnedPlugin
    {
        public static LootableFurniturePlugin Instance { get; private set; }

        public Microsoft.Extensions.Logging.ILogger PluginLogger => Logger;

        public FurniturePluginConfiguration PluginConfig { get; set; }

        private Harmony m_Harmony;

        public LootableFurniturePlugin(IServiceProvider serviceProvider) : base(serviceProvider)
        {
            Instance = this;
        }

        protected override async UniTask OnLoadAsync()
        {
            LoadPluginConfig();

            try
            {
                m_Harmony = new Harmony("com.danil.lootablefurniture");
                m_Harmony.PatchAll(typeof(LootableFurniturePlugin).Assembly);
                Logger.LogInformation("LootableFurniture Harmony patches applied successfully.");
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Failed to apply Harmony patches for LootableFurniture.");
            }

            await UniTask.SwitchToMainThread();
            FurnitureManager.Initialize();

            Logger.LogInformation("LootableFurniture plugin loaded successfully!");
        }

        public void LoadPluginConfig()
        {
            try
            {
                string configPath = Path.Combine(WorkingDirectory, "config.yaml");
                if (File.Exists(configPath))
                {
                    string yaml = File.ReadAllText(configPath);
                    var deserializer = new DeserializerBuilder()
                        .WithNamingConvention(CamelCaseNamingConvention.Instance)
                        .IgnoreUnmatchedProperties()
                        .Build();

                    PluginConfig = deserializer.Deserialize<FurniturePluginConfiguration>(yaml);
                }
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Failed to deserialize config.yaml via YamlDotNet. Falling back to default binder.");
            }

            if (PluginConfig == null)
            {
                PluginConfig = Configuration.Get<FurniturePluginConfiguration>() ?? new FurniturePluginConfiguration();
            }
        }

        protected override async UniTask OnUnloadAsync()
        {
            await UniTask.SwitchToMainThread();

            if (FurnitureManager.Instance != null)
            {
                UnityEngine.Object.Destroy(FurnitureManager.Instance.gameObject);
            }

            if (m_Harmony != null)
            {
                m_Harmony.UnpatchAll("com.danil.lootablefurniture");
                m_Harmony = null;
                Logger.LogInformation("LootableFurniture Harmony patches removed.");
            }

            Instance = null;
            Logger.LogInformation("LootableFurniture plugin unloaded.");
        }
    }
}
