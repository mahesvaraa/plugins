using System;
using Microsoft.Extensions.Logging;
using OpenMod.API.Plugins;
using OpenMod.Unturned.Plugins;

[assembly: PluginMetadata("ZonePlugin", Author = "TraeAI", DisplayName = "ZonePlugin")]

namespace ZonePlugin
{
    public class ZonePlugin : OpenModUnturnedPlugin
    {
        private readonly ILogger<ZonePlugin> m_Logger;

        public ZonePlugin(
            ILogger<ZonePlugin> logger,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_Logger = logger;
        }

        protected override async System.Threading.Tasks.Task OnLoadAsync()
        {
            m_Logger.LogInformation("ZonePlugin loaded!");
        }

        protected override async System.Threading.Tasks.Task OnUnloadAsync()
        {
            m_Logger.LogInformation("ZonePlugin unloaded!");
        }
    }
}
