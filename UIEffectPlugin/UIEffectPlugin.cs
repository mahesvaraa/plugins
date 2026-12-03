using Autofac;
using Microsoft.Extensions.Logging;
using OpenMod.Unturned.Plugins;
using System;
using Microsoft.Extensions.Localization;
using Cysharp.Threading.Tasks;
using OpenMod.API.Plugins;
using OpenMod.Core.Plugins;

[assembly: PluginMetadata("UIEffectPlugin", DisplayName = "UIEffectPlugin", Description = "Плагин для позиционирования UI-эффектов с помощью spacer-ов")]

namespace UIEffectPlugin
{
    public class Plugin : OpenModUnturnedPlugin
    {
        public static Plugin Instance { get; private set; }
        public IStringLocalizer? Localizer { get; private set; }

        public Plugin(
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            Instance = this;
        }

        protected override async UniTask OnLoadAsync()
        {
            try 
            {
                Localizer = LifetimeScope.Resolve<IStringLocalizer<Plugin>>();
            }
            catch
            {
                // Игнорируем ошибку локализации, чтобы плагин загрузился в любом случае
            }
        }

        protected override async UniTask OnUnloadAsync()
        {
            // Плагин выгружен
        }
    }
}
