using System;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Logging;
using OpenMod.API.Plugins;
using OpenMod.Unturned.Plugins;
using MegaBoss.Services;

[assembly: PluginMetadata("MegaBoss", DisplayName = "MegaBoss")]

namespace MegaBoss
{
    public class BossPlugin : OpenModUnturnedPlugin
    {
        private readonly IBossService m_BossService;
        private readonly ILogger<BossPlugin> m_Logger;

        public BossPlugin(
            IBossService bossService,
            ILogger<BossPlugin> logger,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_BossService = bossService;
            m_Logger = logger;
        }

        protected override UniTask OnLoadAsync()
        {
            m_Logger.LogInformation("MegaBoss plugin loaded successfully!");
            return UniTask.CompletedTask;
        }

        protected override UniTask OnUnloadAsync()
        {
            if (m_BossService.IsActive)
            {
                m_BossService.StopBoss();
            }
            m_Logger.LogInformation("MegaBoss plugin unloaded.");
            return UniTask.CompletedTask;
        }
    }
}
