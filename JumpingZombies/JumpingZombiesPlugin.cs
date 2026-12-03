using System;
using Microsoft.Extensions.Logging;
using OpenMod.API.Plugins;
using OpenMod.Unturned.Plugins;
using Cysharp.Threading.Tasks;
using Autofac;

[assembly: PluginMetadata("JumpingZombies", DisplayName = "Jumping Zombies")]

namespace JumpingZombies
{
    public class JumpingZombiesPlugin : OpenModUnturnedPlugin
    {
        private readonly ILogger<JumpingZombiesPlugin> _logger;

        public JumpingZombiesPlugin(
            ILogger<JumpingZombiesPlugin> logger,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            _logger = logger;
        }

        protected override async UniTask OnLoadAsync()
        {
            _logger.LogInformation("JumpingZombies loaded!");
            
            // Add component to existing zombies
            foreach (var region in SDG.Unturned.ZombieManager.regions)
            {
                foreach (var zombie in region.zombies)
                {
                    if (zombie != null && zombie.gameObject.GetComponent<Components.ZombieJumpComponent>() == null)
                    {
                        zombie.gameObject.AddComponent<Components.ZombieJumpComponent>();
                    }
                }
            }

            await UniTask.CompletedTask;
        }

        protected override async UniTask OnUnloadAsync()
        {
            _logger.LogInformation("JumpingZombies unloaded!");
            await UniTask.CompletedTask;
        }
    }
}
