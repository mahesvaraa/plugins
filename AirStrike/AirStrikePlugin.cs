using System;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using OpenMod.API.Plugins;
using OpenMod.Unturned.Plugins;
using OpenMod.API.Permissions;
using OpenMod.Core.Permissions;
using Cysharp.Threading.Tasks;

[assembly: PluginMetadata("AirStrike", DisplayName = "AirStrike", Author = "Danil", Description = "Allows calling airstrikes with binoculars.")]

namespace AirStrike
{
    public class AirStrikePlugin : OpenModUnturnedPlugin
    {
        private readonly ILogger<AirStrikePlugin> m_Logger;
        private readonly IPermissionRegistry m_PermissionRegistry;
        private HarmonyLib.Harmony m_Harmony;

        public static AirStrikePlugin Instance { get; private set; }
        public IServiceProvider ServiceProvider { get; }
        public new AirStrikeConfiguration Configuration => base.Configuration.Get<AirStrikeConfiguration>();

        public AirStrikePlugin(
            ILogger<AirStrikePlugin> logger, 
            IPermissionRegistry permissionRegistry,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_Logger = logger;
            m_PermissionRegistry = permissionRegistry;
            ServiceProvider = serviceProvider;
            Instance = this;
        }

        protected override UniTask OnLoadAsync()
        {
            m_Logger.LogInformation("AirStrike plugin has been loaded!");
            
            // Register permission explicitly to avoid "Permission is not registered" error
            // We register it as "airstrike.call" so it can be checked exactly as in config
            m_PermissionRegistry.RegisterPermission(this, "airstrike.call", "Permission to call an airstrike using binoculars.");

            m_Harmony = new HarmonyLib.Harmony("AirStrike");
            m_Harmony.PatchAll(typeof(AirStrikePlugin).Assembly);

            return UniTask.CompletedTask;
        }

        protected override UniTask OnUnloadAsync()
        {
            m_Logger.LogInformation("AirStrike plugin has been unloaded!");
            
            m_Harmony?.UnpatchAll("AirStrike");
            m_Harmony = null;

            if (Instance == this)
            {
                Instance = null;
            }

            return UniTask.CompletedTask;
        }
    }
}
