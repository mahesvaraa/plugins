using System;
using System.Reflection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using OpenMod.API.Plugins;
using OpenMod.Unturned.Plugins;
using Cysharp.Threading.Tasks;
using HarmonyLib;

[assembly: PluginMetadata("AdvancedAIBots", DisplayName = "Advanced AI Bots")]

namespace AdvancedAIBots
{
    public class AdvancedAIBotsPlugin : OpenModUnturnedPlugin
    {
        private readonly ILogger<AdvancedAIBotsPlugin> m_Logger;
        private Harmony? m_Harmony;

        public AdvancedAIBotsPlugin(
            ILogger<AdvancedAIBotsPlugin> logger,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_Logger = logger;
        }

        protected override UniTask OnLoadAsync()
        {
            m_Harmony = new Harmony("AdvancedAIBots");
            m_Harmony.PatchAll(Assembly.GetExecutingAssembly());

            m_Logger.LogInformation("AdvancedAIBots plugin has been loaded!");
            m_Logger.LogInformation("Author: Danil");
            return UniTask.CompletedTask;
        }

        protected override UniTask OnUnloadAsync()
        {
            m_Harmony?.UnpatchAll("AdvancedAIBots");
            m_Logger.LogInformation("AdvancedAIBots plugin has been unloaded!");
            return UniTask.CompletedTask;
        }
    }
}
