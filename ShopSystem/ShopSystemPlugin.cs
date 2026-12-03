using System;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using OpenMod.API.Plugins;
using OpenMod.Unturned.Plugins;
using Cysharp.Threading.Tasks;

using Microsoft.Extensions.DependencyInjection;
using ShopSystem.Database;

[assembly: PluginMetadata("ShopSystem", DisplayName = "ShopSystem")]

namespace ShopSystem
{
    public class ShopSystemPlugin : OpenModUnturnedPlugin
    {
        private readonly IDatabaseProvider m_DatabaseProvider;

        public ShopSystemPlugin(IDatabaseProvider databaseProvider, IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_DatabaseProvider = databaseProvider;
        }

        protected override async UniTask OnLoadAsync()
        {
            Logger.LogInformation("ShopSystem v{0} by {1} is loading...", Version, Author);

            // Инициализируем БД
            var dbPath = System.IO.Path.Combine(WorkingDirectory, "ShopSystem.db");
            m_DatabaseProvider.Initialize(dbPath);

            Logger.LogInformation("ShopSystem has been loaded successfully!");
            await UniTask.CompletedTask;
        }

        protected override async UniTask OnUnloadAsync()
        {
            Logger.LogInformation("ShopSystem has been unloaded!");
            await UniTask.CompletedTask;
        }
    }
}
