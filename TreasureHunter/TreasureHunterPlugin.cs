using System;
using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OpenMod.API.Plugins;
using OpenMod.Unturned.Plugins;
using Cysharp.Threading.Tasks;
using HarmonyLib;
using Autofac;

[assembly: PluginMetadata("TreasureHunter", DisplayName = "TreasureHunter", Description = "Players can dig for hidden treasures using a paddle.")]

namespace TreasureHunter
{
    public class TreasureHunterPlugin : OpenModUnturnedPlugin
    {
        private readonly ILogger<TreasureHunterPlugin> m_Logger;
        private ITreasureManager m_TreasureManager;
        private Harmony m_Harmony;

        public static TreasureHunterPlugin Instance { get; private set; }

        public TreasureHunterPlugin(IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_Logger = serviceProvider.GetRequiredService<ILogger<TreasureHunterPlugin>>();
            Instance = this;
        }

        protected override async UniTask OnLoadAsync()
        {
            m_Logger.LogInformation("TreasureHunter plugin is loading...");

            m_TreasureManager = LifetimeScope.Resolve<ITreasureManager>();
            await m_TreasureManager.InitializeAsync(this.WorkingDirectory);

            m_Harmony = new Harmony("com.trae.treasurehunter");
            m_Harmony.PatchAll(typeof(TreasureHunterPlugin).Assembly);

            m_Logger.LogInformation("TreasureHunter plugin has been loaded!");
        }

        protected override async UniTask OnUnloadAsync()
        {
            if (m_TreasureManager != null)
            {
                m_TreasureManager.Shutdown();
            }

            if (m_Harmony != null)
            {
                m_Harmony.UnpatchAll("com.trae.treasurehunter");
            }

            m_Logger.LogInformation("TreasureHunter plugin has been unloaded!");
            Instance = null;
        }
    }
}
