using System;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Localization;
using OpenMod.API.Commands;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using UnturnedMasterControl.Services;

namespace UnturnedMasterControl.Commands
{
    [Command("mcreload")]
    [CommandDescription("Reload Master Control configuration")]
    public class ReloadConfigCommand : OpenMod.Core.Commands.Command
    {
        private readonly IConfigService _configService;
        private readonly ISecurityService _securityService;
        private readonly IZombieService _zombieService;
        private readonly IPlayerService _playerService;
        private readonly IItemService _itemService;
        private readonly IVehicleService _vehicleService;
        private readonly IBuildingService _buildingService;
        private readonly IEnvironmentService _environmentService;
        private readonly IAnimalService _animalService;
        private readonly IResourceService _resourceService;

        public ReloadConfigCommand(
            IConfigService configService,
            ISecurityService securityService,
            IZombieService zombieService,
            IPlayerService playerService,
            IItemService itemService,
            IVehicleService vehicleService,
            IBuildingService buildingService,
            IEnvironmentService environmentService,
            IAnimalService animalService,
            IResourceService resourceService,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            _configService = configService;
            _securityService = securityService;
            _zombieService = zombieService;
            _playerService = playerService;
            _itemService = itemService;
            _vehicleService = vehicleService;
            _buildingService = buildingService;
            _environmentService = environmentService;
            _animalService = animalService;
            _resourceService = resourceService;
        }

        protected override async Task OnExecuteAsync()
        {
            if (!await _securityService.HasAccessAsync(Context.Actor, "Reload"))
            {
                await Context.Actor.PrintMessageAsync("You don't have permission to reload the config.");
                return;
            }

            // Reload persistent changes from DB
            await _configService.ReloadAsync();

            // In our ConfigService, configs are loaded on demand. 
            // Calling ApplySettings on each service will trigger a fresh load.
            _zombieService.ApplySettings();
            _playerService.ApplySettings();
            _itemService.ApplySettings();
            _vehicleService.ApplySettings();
            _buildingService.ApplySettings();
            _environmentService.ApplySettings();
            _animalService.ApplySettings();
            _resourceService.ApplySettings();

            await Context.Actor.PrintMessageAsync("Master Control configuration reloaded and applied.");
        }
    }
}
