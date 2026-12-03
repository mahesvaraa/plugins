using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Configuration;
using OpenMod.API.Ioc;
using OpenMod.API.Plugins;
using PurchaseZones.Services;
using PurchaseZones.Events;
using System.Linq;
using System.IO;
using OpenMod.API;
using System;

namespace PurchaseZones
{
    public class ServiceConfigurator : IServiceConfigurator
    {
        public void ConfigureServices(IOpenModServiceConfigurationContext openModStartupContext, IServiceCollection serviceCollection)
        {
            serviceCollection.AddSingleton<Configuration>(sp =>
            {
                var pluginAccessor = sp.GetRequiredService<IPluginAccessor<PurchaseZonesPlugin>>();
                var plugin = pluginAccessor.Instance;
                if (plugin == null) return new Configuration();
                return plugin.Configuration.Get<Configuration>() ?? new Configuration();
            });

            serviceCollection.AddSingleton<PurchaseZoneManager>();
            serviceCollection.AddSingleton<PlayerInputHandler>();
            serviceCollection.AddSingleton<IStringLocalizer<PurchaseZonesPlugin>>(sp =>
            {
                return new PurchaseZonesLocalizer<PurchaseZonesPlugin>(() =>
                {
                    var factory = sp.GetRequiredService<IStringLocalizerFactory>();
                    var pluginAccessor = sp.GetRequiredService<IPluginAccessor<PurchaseZonesPlugin>>();
                    var plugin = pluginAccessor.Instance;

                    if (plugin == null)
                    {
                        plugin = sp.GetServices<IOpenModPlugin>().OfType<PurchaseZonesPlugin>().FirstOrDefault();
                    }

                    if (plugin == null)
                    {
                        var host = sp.GetRequiredService<IOpenModHost>();
                        var fallbackPath = Path.Combine(host.WorkingDirectory, "plugins", "PurchaseZones", "Translations");
                        return factory.Create("translations", fallbackPath);
                    }

                    return factory.Create("translations", Path.Combine(plugin.WorkingDirectory, "Translations"));
                });
            });
        }
    }
}
