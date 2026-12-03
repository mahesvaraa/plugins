using System;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Logging;
using OpenMod.API.Plugins;
using OpenMod.Unturned.Plugins;
using ArenaZone.Services;

[assembly: PluginMetadata("ArenaZone", DisplayName = "ArenaZone")]

namespace ArenaZone
{
    public class ArenaPlugin : OpenModUnturnedPlugin
    {
        private readonly IArenaService m_ArenaService;

        public ArenaPlugin(IArenaService arenaService, IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_ArenaService = arenaService;
        }

        protected override async UniTask OnLoadAsync()
        {
            Logger.LogInformation("ArenaZone v{0} loaded successfully!", Version);
            await UniTask.CompletedTask;
        }

        protected override async UniTask OnUnloadAsync()
        {
            m_ArenaService.StopArena();
            Logger.LogInformation("ArenaZone unloaded.");
            await UniTask.CompletedTask;
        }
    }
}
