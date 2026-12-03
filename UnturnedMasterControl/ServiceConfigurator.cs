using System;
using Microsoft.Extensions.DependencyInjection;
using OpenMod.API.Ioc;
using UnturnedMasterControl.Services;
using UnturnedMasterControl.Database;

namespace UnturnedMasterControl
{
    public class ServiceConfigurator : IServiceConfigurator
    {
        public void ConfigureServices(IOpenModServiceConfigurationContext context, IServiceCollection services)
        {
            services.AddSingleton<IConfigService, ConfigService>();
            services.AddSingleton<IDatabaseService, DatabaseService>();
            services.AddSingleton<IUndoService, UndoService>();
            services.AddSingleton<IZombieService, ZombieService>();
            services.AddSingleton<IPlayerService, PlayerService>();
            services.AddSingleton<IBuildingService, BuildingService>();
            services.AddSingleton<IResourceService, ResourceService>();
            services.AddSingleton<IItemService, ItemService>();
            services.AddSingleton<IAnimalService, AnimalService>();
            services.AddSingleton<IEnvironmentService, EnvironmentService>();
            services.AddSingleton<IVehicleService, VehicleService>();
            services.AddSingleton<ILoggingService, LoggingService>();
            services.AddSingleton<IValidationService, ValidationService>();
            services.AddSingleton<ISecurityService, SecurityService>();
            services.AddSingleton<IUIManager, UIManager>();
            services.AddSingleton<IPerformanceMonitor, PerformanceMonitor>();
        }
    }
}
