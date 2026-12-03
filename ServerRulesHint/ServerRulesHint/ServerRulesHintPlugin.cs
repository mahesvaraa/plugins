using System;
using OpenMod.API.Plugins;
using OpenMod.Unturned.Plugins;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using Cysharp.Threading.Tasks;

[assembly: PluginMetadata("ServerRulesHint", DisplayName = "ServerRulesHint", Description = "Показывает правила сервера через HintMessage")]

namespace ServerRulesHint
{
    public class ServerRulesHintPlugin : OpenModUnturnedPlugin
    {
        private readonly ILogger<ServerRulesHintPlugin> m_Logger;

        public ServerRulesHintPlugin(
            ILogger<ServerRulesHintPlugin> logger,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_Logger = logger;
        }

        protected override async UniTask OnLoadAsync()
        {
            m_Logger.LogInformation("Плагин ServerRulesHint успешно загружен!");
            m_Logger.LogInformation("Правила: " + Configuration.GetValue<string>("RulesText"));
        }

        protected override async UniTask OnUnloadAsync()
        {
            m_Logger.LogInformation("Плагин ServerRulesHint выгружен.");
        }
    }
}
