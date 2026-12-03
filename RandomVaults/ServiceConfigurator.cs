using Microsoft.Extensions.DependencyInjection;
using OpenMod.API.Ioc;
using OpenMod.API.Eventing;

namespace RandomVaults
{
    public class ServiceConfigurator : IServiceConfigurator
    {
        public void ConfigureServices(IOpenModServiceConfigurationContext openModStartupContext, IServiceCollection serviceCollection)
        {
            serviceCollection.AddSingleton<IVaultStorage, VaultStorage>();
            serviceCollection.AddSingleton<ILootGenerator, LootGenerator>();
            serviceCollection.AddSingleton<IVaultManager, VaultManager>();
            
            serviceCollection.AddTransient<IEventListener, VaultEventListener>();
        }
    }
}
