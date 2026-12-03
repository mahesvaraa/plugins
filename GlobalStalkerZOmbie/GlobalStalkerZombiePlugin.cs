using System;
using System.Reflection;
using Cysharp.Threading.Tasks;
using GlobalStalkerZombie.Configuration;
using GlobalStalkerZombie.Services;
using HarmonyLib;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using OpenMod.API.Plugins;
using OpenMod.Unturned.Plugins;

[assembly: PluginMetadata("GlobalStalkerZombie", DisplayName = "Global Stalker Zombie")]

namespace GlobalStalkerZombie
{
    public class GlobalStalkerZombiePlugin : OpenModUnturnedPlugin
    {
        public static GlobalStalkerZombiePlugin? Instance { get; private set; }

        private readonly ILogger<GlobalStalkerZombiePlugin> m_Logger;
        private Harmony? m_Harmony;
        private StalkerZombieManager? m_StalkerManager;

        public GlobalStalkerZombiePlugin(
            ILogger<GlobalStalkerZombiePlugin> logger,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_Logger = logger;
            Instance = this;
        }

        protected override UniTask OnLoadAsync()
        {
            try
            {
                // 1. Initialize Reflection Cache
                StalkerReflectionCache.Initialize(m_Logger);

                // 2. Apply Harmony Patches
                m_Harmony = new Harmony("GlobalStalkerZombie");
                m_Harmony.PatchAll(Assembly.GetExecutingAssembly());
                m_Logger.LogInformation("Harmony patches applied successfully.");

                // 3. Load configuration
                var config = Configuration.Get<StalkerPluginConfiguration>() ?? new StalkerPluginConfiguration();

                // 4. Initialize Manager
                m_StalkerManager = new StalkerZombieManager(config, m_Logger);
                m_StalkerManager.Initialize();

                m_Logger.LogInformation("GlobalStalkerZombie plugin loaded successfully!");
            }
            catch (Exception ex)
            {
                m_Logger.LogError(ex, "Failed to load GlobalStalkerZombie plugin.");
            }

            return UniTask.CompletedTask;
        }

        protected override UniTask OnUnloadAsync()
        {
            try
            {
                m_StalkerManager?.Dispose();
                m_StalkerManager = null;

                m_Harmony?.UnpatchAll("GlobalStalkerZombie");
                m_Harmony = null;

                m_Logger.LogInformation("GlobalStalkerZombie plugin unloaded.");
            }
            catch (Exception ex)
            {
                m_Logger.LogError(ex, "Error while unloading GlobalStalkerZombie plugin.");
            }

            Instance = null;
            return UniTask.CompletedTask;
        }
    }
}
