using System;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Localization;
using OpenMod.API.Plugins;
using OpenMod.Unturned.Plugins;
using UnturnedMasterControl.Services;
using Microsoft.Extensions.DependencyInjection;
using Cysharp.Threading.Tasks;

[assembly: PluginMetadata("UnturnedMasterControl", Author = "Danil", DisplayName = "Unturned Master Control")]

namespace UnturnedMasterControl
{
    public class UnturnedMasterControlPlugin : OpenModUnturnedPlugin
    {
        public static UnturnedMasterControlPlugin Instance { get; private set; }
        private readonly IConfiguration _configuration;
        private readonly IStringLocalizer _stringLocalizer;
        public IServiceProvider ServiceProvider { get; private set; }
        public IConfigService ConfigService { get; private set; }

        public UnturnedMasterControlPlugin(
            IConfiguration configuration,
            IStringLocalizer stringLocalizer,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            _configuration = configuration;
            _stringLocalizer = stringLocalizer;
            ServiceProvider = serviceProvider;
        }

        protected override async UniTask OnLoadAsync()
        {
            Instance = this;
            // Initialization logic here
            await UniTask.SwitchToMainThread();
            
            ConfigService = ServiceProvider.GetRequiredService<IConfigService>();

            var zombieService = this.ServiceProvider.GetRequiredService<IZombieService>();
            zombieService?.ApplySettings();

            var playerService = this.ServiceProvider.GetRequiredService<IPlayerService>();
            playerService?.ApplySettings();

            var itemService = this.ServiceProvider.GetRequiredService<IItemService>();
            itemService?.ApplySettings();

            var animalService = this.ServiceProvider.GetRequiredService<IAnimalService>();
            animalService?.ApplySettings();

            var buildingService = this.ServiceProvider.GetRequiredService<IBuildingService>();
            buildingService?.ApplySettings();

            var resourceService = this.ServiceProvider.GetRequiredService<IResourceService>();
            resourceService?.ApplySettings();

            UnityEngine.Debug.Log("Unturned Master Control loaded!");
        }

        protected override async UniTask OnUnloadAsync()
        {
            // Cleanup logic here
            await UniTask.SwitchToMainThread();
            UnityEngine.Debug.Log("Unturned Master Control unloaded!");
        }
    }
}
