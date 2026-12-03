using System;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;

using OpenMod.API.Commands;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Players;
using UnturnedMasterControl.UI;

namespace UnturnedMasterControl.Commands
{
    [Command("mcmenu")]
    [CommandDescription("Open Master Control UI Menu")]
    [CommandActor(typeof(UnturnedPlayer))]
    public class MenuCommand : UnturnedCommand
    {
        public MenuCommand(IServiceProvider serviceProvider) : base(serviceProvider)
        {
        }

        protected override async UniTask OnExecuteAsync()
        {
            var player = (UnturnedPlayer)Context.Actor;
            MasterControlUI.Open(player.Player);
            await UniTask.CompletedTask;
        }
    }
}
