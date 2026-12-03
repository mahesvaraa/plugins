using System;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using OpenMod.API.Plugins;
using OpenMod.Unturned.Plugins;
using OpenMod.API.Permissions;
using OpenMod.Core.Permissions;
using Cysharp.Threading.Tasks;
using SDG.Unturned;
using Autofac;

[assembly: PluginMetadata("RandomVaults", DisplayName = "RandomVaults", Description = "Automatically spawns and manages vaults in random locations on the map.")]

namespace RandomVaults
{
    public class RandomVaultsPlugin : OpenModUnturnedPlugin
    {
        private ILogger<RandomVaultsPlugin> m_Logger;
        private IVaultManager m_VaultManager;

        public static RandomVaultsPlugin Instance { get; private set; }

        public RandomVaultsPlugin(IServiceProvider serviceProvider) : base(serviceProvider)
        {
            Instance = this;
        }

        protected override async UniTask OnLoadAsync()
        {
            m_Logger = LifetimeScope.Resolve<ILogger<RandomVaultsPlugin>>();
            m_Logger.LogInformation("RandomVaults plugin is loading...");

            m_VaultManager = LifetimeScope.Resolve<IVaultManager>();
            
            if (m_VaultManager != null)
            {
                await m_VaultManager.InitializeAsync(this.WorkingDirectory);
            }

            m_Logger.LogInformation("RandomVaults plugin has been loaded!");
        }

        protected override async UniTask OnUnloadAsync()
        {
            if (m_VaultManager != null)
            {
                m_VaultManager.Shutdown();
                m_VaultManager.ClearAllVaults();
            }

            m_Logger.LogInformation("RandomVaults plugin has been unloaded!");
            
            if (Instance == this)
            {
                Instance = null;
            }
        }
    }
}
