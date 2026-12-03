using System;
using Cysharp.Threading.Tasks;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Players;
using OpenMod.Unturned.Users;
using Microsoft.Extensions.Localization;
using OpenMod.Core.Permissions;

namespace ArmorPlates
{
    [Command("armor")]
    [CommandDescription("Replenish armor plates")]
    [CommandActor(typeof(UnturnedUser))]
    [RegisterCommandPermission("armorplates.armor")]
    public class ArmorCommand : UnturnedCommand
    {
        public ArmorCommand(IServiceProvider serviceProvider) : base(serviceProvider)
        {
        }

        protected override async UniTask OnExecuteAsync()
        {
            var user = (UnturnedUser)Context.Actor;
            
            await UniTask.SwitchToMainThread();
            
            // Call the replenish logic from the plugin instance
            ArmorPlatesPlugin.Instance.ReplenishArmor(user.Player.Player);
        }
    }
}
