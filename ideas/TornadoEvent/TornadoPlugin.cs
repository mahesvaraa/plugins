using System;
using Cysharp.Threading.Tasks;
using TornadoEvent.Services;
using Microsoft.Extensions.Logging;
using OpenMod.API.Plugins;
using OpenMod.Unturned.Plugins;

[assembly: PluginMetadata("TornadoEvent", DisplayName = "Tornado Disaster Event")]

namespace TornadoEvent
{
    public class TornadoPlugin : OpenModUnturnedPlugin
    {
        private readonly ITornadoService _tornadoService;
        private readonly ILogger<TornadoPlugin> _logger;

        public TornadoPlugin(
            ITornadoService tornadoService,
            ILogger<TornadoPlugin> logger,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            _tornadoService = tornadoService;
            _logger = logger;
        }

        protected override async UniTask OnLoadAsync()
        {
            _logger.LogInformation("TornadoEvent plugin loaded successfully!");
            await UniTask.CompletedTask;
        }

        protected override async UniTask OnUnloadAsync()
        {
            _tornadoService?.StopTornado();
            _logger.LogInformation("TornadoEvent plugin unloaded.");
            await UniTask.CompletedTask;
        }
    }
}
