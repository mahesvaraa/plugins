using Autofac;
using OpenMod.API.Plugins;
using ArenaZone.Services;

namespace ArenaZone
{
    public class ContainerConfigurator : IPluginContainerConfigurator
    {
        public void ConfigureContainer(IPluginServiceConfigurationContext context)
        {
            context.ContainerBuilder.RegisterType<ArenaService>().As<IArenaService>().SingleInstance();
        }
    }
}
