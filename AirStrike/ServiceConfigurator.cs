using Microsoft.Extensions.DependencyInjection;
using OpenMod.API.Ioc;
using AirStrike.API;
using AirStrike.Services;
using Microsoft.Extensions.Localization;
using OpenMod.API.Plugins;
using System.Linq;

namespace AirStrike
{
    public class ServiceConfigurator : IServiceConfigurator
    {
        public void ConfigureServices(IOpenModServiceConfigurationContext openModStartupContext, IServiceCollection serviceCollection)
        {
            serviceCollection.AddSingleton<IAirstrikeService, AirstrikeService>();
        }
    }
}
