using System;
using Cysharp.Threading.Tasks;
using GuardedAirdrop.Models;
using GuardedAirdrop.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using OpenMod.API.Plugins;
using OpenMod.Unturned.Plugins;

[assembly: PluginMetadata("GuardedAirdrop", DisplayName = "Guarded Airdrop")]

namespace GuardedAirdrop
{
    public class GuardedAirdropPlugin : OpenModUnturnedPlugin
    {
        private readonly IGuardedAirdropService _airdropService;
        private readonly ILogger<GuardedAirdropPlugin> _logger;

        public GuardedAirdropPlugin(
            IGuardedAirdropService airdropService,
            ILogger<GuardedAirdropPlugin> logger,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            _airdropService = airdropService;
            _logger = logger;
        }

        protected override async UniTask OnLoadAsync()
        {
            _logger.LogInformation("GuardedAirdrop plugin loaded successfully!");
            await UniTask.CompletedTask;
        }

        protected override async UniTask OnUnloadAsync()
        {
            _airdropService?.StopActiveEvent();
            _logger.LogInformation("GuardedAirdrop plugin unloaded.");
            await UniTask.CompletedTask;
        }
    }
}

