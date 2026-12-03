using System;
using Cysharp.Threading.Tasks;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;

namespace AnimalControl.Commands
{
    [Command("bear")]
    [CommandDescription("Spawns a bear and takes control over it with WASD + LMB attack.")]
    public class CommandBear : UnturnedCommand
    {
        public CommandBear(IServiceProvider serviceProvider) : base(serviceProvider)
        {
        }

        protected override async UniTask OnExecuteAsync()
        {
            if (Context.Actor is not UnturnedUser unturnedUser)
            {
                await Context.Actor.PrintMessageAsync("This command can only be used by players.");
                return;
            }

            await UniTask.SwitchToMainThread();

            var player = unturnedUser.Player.Player;
            if (player == null || player.life.isDead)
            {
                await Context.Actor.PrintMessageAsync("Cannot use while dead.");
                return;
            }

            // Unturned Bear ID = 5
            bool success = AnimalControlPlugin.Instance?.StartControl(player, 5) ?? false;
            if (success)
            {
                await Context.Actor.PrintMessageAsync("Controlling Bear! WASD to move, Shift to sprint, LMB/Space to swipe, /stopanimal to exit.");
            }
            else
            {
                await Context.Actor.PrintMessageAsync("Failed to spawn or take control of the bear.");
            }
        }
    }
}
