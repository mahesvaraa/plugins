using Autofac;
using OpenMod.API.Plugins;
using ShopSystem.Database;
using ShopSystem.Services;

namespace ShopSystem
{
    // Используем IPluginContainerConfigurator специально для плагинов
    public class ContainerConfigurator : IPluginContainerConfigurator
    {
        public void ConfigureContainer(IPluginServiceConfigurationContext context)
        {
            // Регистрация БД (LiteDB) как Singleton, чтобы избежать Sharing violation
            context.ContainerBuilder.RegisterType<LiteDbProvider>().As<IDatabaseProvider>().SingleInstance();

            // Регистрация сервисов плагина
            context.ContainerBuilder.RegisterType<PlayerService>().As<IPlayerService>().InstancePerLifetimeScope();
            context.ContainerBuilder.RegisterType<EconomyService>().As<IEconomyService>().InstancePerLifetimeScope();
            context.ContainerBuilder.RegisterType<ShopService>().As<IShopService>().InstancePerLifetimeScope();
            context.ContainerBuilder.RegisterType<RankService>().As<IRankService>().InstancePerLifetimeScope();
            context.ContainerBuilder.RegisterType<VaultSellService>().As<IVaultSellService>().InstancePerLifetimeScope();
        }
    }
}
