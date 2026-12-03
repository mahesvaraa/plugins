using Microsoft.Extensions.DependencyInjection;
using OpenMod.API.Ioc;
using Microsoft.Extensions.Localization;
using OpenMod.API.Plugins;
using System.Linq;
using System.IO;
using OpenMod.API;

namespace WoundedState
{
    public class ServiceConfigurator : IServiceConfigurator
    {
        public void ConfigureServices(IOpenModServiceConfigurationContext openModStartupContext, IServiceCollection serviceCollection)
        {
            serviceCollection.AddSingleton<IStringLocalizer<WoundedStatePlugin>>(sp =>
            {
                return new WoundedStateLocalizer<WoundedStatePlugin>(() =>
                {
                    var factory = sp.GetRequiredService<IStringLocalizerFactory>();
                    var pluginAccessor = sp.GetRequiredService<IPluginAccessor<WoundedStatePlugin>>();
                    var plugin = pluginAccessor.Instance;

                    if (plugin == null)
                    {
                        plugin = sp.GetServices<IOpenModPlugin>().OfType<WoundedStatePlugin>().FirstOrDefault();
                    }

                    if (plugin == null)
                    {
                        var host = sp.GetRequiredService<IOpenModHost>();
                        var fallbackPath = Path.GetFullPath(Path.Combine(host.WorkingDirectory, "plugins", "WoundedState", "Translations"));
                        if (!Directory.Exists(fallbackPath)) Directory.CreateDirectory(fallbackPath);
                        return factory.Create("translations", fallbackPath);
                    }

                    var pluginPath = Path.GetFullPath(Path.Combine(plugin.WorkingDirectory, "Translations"));
                    if (!Directory.Exists(pluginPath)) Directory.CreateDirectory(pluginPath);
                    
                    // Copy embedded translations to physical files if they don't exist
                    var assembly = typeof(WoundedStatePlugin).Assembly;
                    string[] resources = { "translations.yaml", "translations.ru.yaml" };
                    foreach (var res in resources)
                    {
                        var filePath = Path.Combine(pluginPath, res);
                        try
                        {
                            if (!File.Exists(filePath))
                            {
                                var resourceName = $"WoundedState.Translations.{res}";
                                using var stream = assembly.GetManifestResourceStream(resourceName);
                                if (stream != null)
                                {
                                    using var fileStream = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.ReadWrite);
                                    stream.CopyTo(fileStream);
                                }
                            }
                        }
                        catch (IOException)
                        {
                            // Ignore sharing violations, the file is already there or being used
                        }
                    }

                    return factory.Create("translations", pluginPath);
                });
            });
        }
    }
}
