using System;
using System.IO;
using Cysharp.Threading.Tasks;
using HarmonyLib;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using OpenMod.API.Plugins;
using OpenMod.Unturned.Plugins;
using SDG.Unturned;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

[assembly: PluginMetadata("VendingMachineShop", DisplayName = "VendingMachineShop", Author = "Danil")]

namespace VendingMachineShop
{
    public class VendingMachineShopPlugin : OpenModUnturnedPlugin
    {
        public static VendingMachineShopPlugin Instance { get; private set; }

        public ILogger PluginLogger => Logger;

        public VendingPluginConfiguration PluginConfig { get; set; }

        private Harmony m_Harmony;

        public VendingMachineShopPlugin(IServiceProvider serviceProvider) : base(serviceProvider)
        {
            Instance = this;
        }

        protected override async UniTask OnLoadAsync()
        {
            LoadPluginConfig();

            try
            {
                m_Harmony = new Harmony("com.danil.vendingmachineshop");
                m_Harmony.PatchAll(typeof(VendingMachineShopPlugin).Assembly);
                Logger.LogInformation("VendingMachineShop Harmony patches applied successfully.");
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Failed to apply Harmony patches for VendingMachineShop.");
            }

            await UniTask.SwitchToMainThread();
            VendingPowerService.Initialize();

            Level.onLevelLoaded += OnLevelLoaded;

            if (Level.isLoaded)
            {
                VendingManager.DiscoverAndRegisterMachines();
            }

            Logger.LogInformation("VendingMachineShop plugin loaded!");
        }

        private void OnLevelLoaded(int level)
        {
            VendingManager.DiscoverAndRegisterMachines();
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

                    PluginConfig = deserializer.Deserialize<VendingPluginConfiguration>(yaml);
                }
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Failed to deserialize config.yaml via YamlDotNet. Using default binder.");
            }

            if (PluginConfig == null)
            {
                PluginConfig = Configuration.Get<VendingPluginConfiguration>() ?? new VendingPluginConfiguration();
            }
        }

        protected override async UniTask OnUnloadAsync()
        {
            await UniTask.SwitchToMainThread();
            Level.onLevelLoaded -= OnLevelLoaded;
            VendingPowerService.Unload();

            if (m_Harmony != null)
            {
                m_Harmony.UnpatchAll("com.danil.vendingmachineshop");
                m_Harmony = null;
                Logger.LogInformation("VendingMachineShop Harmony patches removed.");
            }

            Instance = null;
            Logger.LogInformation("VendingMachineShop plugin unloaded.");
        }
    }
}
