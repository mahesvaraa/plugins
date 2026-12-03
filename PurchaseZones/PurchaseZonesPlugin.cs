using System;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Logging;
using OpenMod.API.Plugins;
using OpenMod.Unturned.Plugins;

[assembly: PluginMetadata("PurchaseZones", DisplayName = "PurchaseZones", Author = "Danil", Description = "Плагин для создания программных зон покупки предметов")]

namespace PurchaseZones
{
    public class PurchaseZonesPlugin : OpenModUnturnedPlugin
    {
        private readonly ILogger<PurchaseZonesPlugin> m_Logger;

        public PurchaseZonesPlugin(
            ILogger<PurchaseZonesPlugin> logger,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_Logger = logger;
        }

        protected override async UniTask OnLoadAsync()
        {
            m_Logger.LogInformation("PurchaseZones plugin has been loaded!");
            await UniTask.CompletedTask;
        }

        protected override async UniTask OnUnloadAsync()
        {
            m_Logger.LogInformation("PurchaseZones plugin has been unloaded!");
            await UniTask.CompletedTask;
        }
    }
}
