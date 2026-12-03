using Autofac;
using OpenMod.API.Plugins;
using MegaBoss.Services;

namespace MegaBoss
{
    public class ContainerConfigurator : IPluginContainerConfigurator
    {
        public void ConfigureContainer(IPluginServiceConfigurationContext context)
        {
            context.ContainerBuilder.RegisterType<BossService>()
                .As<IBossService>()
                .SingleInstance();
        }
    }
}
