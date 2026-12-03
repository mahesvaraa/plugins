#nullable enable
using Microsoft.Extensions.DependencyInjection;
using OpenMod.API.Ioc;
using OpenMod.API.Commands;
using OpenMod.Core.Commands;
using UEssentialsOpenMod.Commands;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Configuration;
using System.Linq;
using OpenMod.API;
using OpenMod.API.Plugins;

using UEssentialsOpenMod.Listeners;
using UEssentialsOpenMod.Events;
using OpenMod.API.Eventing;
using UEssentialsOpenMod.Services;

namespace UEssentialsOpenMod
{
    public class ServiceConfigurator : IServiceConfigurator
    {
        public void ConfigureServices(IOpenModServiceConfigurationContext openModStartupContext, IServiceCollection serviceCollection)
        {
            serviceCollection.AddSingleton<UEssentialsConfiguration>(sp =>
            {
                var pluginAccessor = sp.GetRequiredService<IPluginAccessor<UEssentialsOpenModPlugin>>();
                var plugin = pluginAccessor.Instance;
                if (plugin == null) return new UEssentialsConfiguration();
                return plugin.Configuration.Get<UEssentialsConfiguration>() ?? new UEssentialsConfiguration();
            });

            serviceCollection.AddTransient<IEventListener, BackDeathListener>();
            serviceCollection.AddTransient<IEventListener, AuditListener>();
            serviceCollection.AddTransient<IEventListener, AirdropListener>();
            serviceCollection.AddTransient<IEventListener, BaseLogListener>();
            serviceCollection.AddTransient<IEventListener, DeathListener>();
            serviceCollection.AddTransient<IEventListener, VaultListener>();
            serviceCollection.AddTransient<IEventListener, ChatColorListener>();
            serviceCollection.AddTransient<IEventListener, MuteListener>();
            serviceCollection.AddTransient<IEventListener, ReservedSlotsListener>();
            serviceCollection.AddTransient<IEventListener, DayNightService>();
            serviceCollection.AddTransient<IEventListener, GodVanishService>();
            serviceCollection.AddTransient<IEventListener, InventorySizeService>();

            serviceCollection.AddSingleton<IDayNightService, DayNightService>();
            serviceCollection.AddSingleton<IGodVanishService, GodVanishService>();
            serviceCollection.AddSingleton<IInventorySizeService, InventorySizeService>();
            serviceCollection.AddSingleton<IArrestService, ArrestService>();
            serviceCollection.AddSingleton<IAutoshutdownService, AutoshutdownService>();
            serviceCollection.AddSingleton<IMuteService, MuteService>();
            serviceCollection.AddSingleton<IInventorySaveService, InventorySaveService>();
            serviceCollection.AddSingleton<IHintService, HintService>();

            serviceCollection.Configure<CommandStoreOptions>(options =>
            {
                options.AddCommandSource<TextCommandSource>();
            });

            serviceCollection.AddSingleton<IStringLocalizer<UEssentialsOpenModPlugin>>(sp =>
            {
                return new UEssentialsLocalizer<UEssentialsOpenModPlugin>(() =>
                {
                    var factory = sp.GetRequiredService<IStringLocalizerFactory>();
                    var pluginAccessor = sp.GetRequiredService<IPluginAccessor<UEssentialsOpenModPlugin>>();
                    var plugin = pluginAccessor.Instance;

                    if (plugin == null)
                    {
                        plugin = sp.GetServices<IOpenModPlugin>().OfType<UEssentialsOpenModPlugin>().FirstOrDefault();
                    }

                    if (plugin == null)
                    {
                        // If we still can't find the plugin, we use a default directory but make sure it's absolute
                        // This is a fallback to prevent the "path must be absolute" crash
                        var host = sp.GetRequiredService<IOpenModHost>();
                        var fallbackPath = System.IO.Path.Combine(host.WorkingDirectory, "plugins", "UEssentialsOpenMod", "Translations");
                        return factory.Create("translations", fallbackPath);
                    }

                    return factory.Create("translations", System.IO.Path.Combine(plugin.WorkingDirectory, "Translations"));
                });
            });
        }
    }
}
