using System;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Localization;
using OpenMod.API.Plugins;
using OpenMod.Unturned.Plugins;

using Cysharp.Threading.Tasks;

[assembly: PluginMetadata("WoundedState", DisplayName = "Wounded State")]

namespace WoundedState
{
    public class WoundedStatePlugin : OpenModUnturnedPlugin
    {
        public new WoundedStateConfiguration Configuration { get; private set; }

        public WoundedStatePlugin(
            IConfiguration configuration,
            IStringLocalizer<WoundedStatePlugin> stringLocalizer,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            Configuration = configuration.Get<WoundedStateConfiguration>();
        }

        protected override async UniTask OnLoadAsync()
        {
            // Logging initialization
            Console.WriteLine("WoundedState plugin loaded!");
            await UniTask.CompletedTask;
        }

        protected override async UniTask OnUnloadAsync()
        {
            // Cleanup logic if needed
            await UniTask.CompletedTask;
        }
    }
}
