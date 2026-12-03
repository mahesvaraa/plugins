using System;
using Cysharp.Threading.Tasks;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;

namespace AnimalControl.Commands
{
    [Command("wolf")]
    [CommandDescription("Spawns a wolf and takes control over it with WASD + LMB attack.")]
    public class CommandWolf : UnturnedCommand
    {
        public CommandWolf(IServiceProvider serviceProvider) : base(serviceProvider)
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

            // Unturned Wolf ID = 3
            bool success = AnimalControlPlugin.Instance?.StartControl(player, 3) ?? false;
            if (success)
            {
                await Context.Actor.PrintMessageAsync("Controlling Wolf! WASD to move, Shift to sprint, LMB/Space to bite, /stopanimal to exit.");
            }
            else
            {
                await Context.Actor.PrintMessageAsync("Failed to spawn or take control of the wolf.");
            }
        }
    }
}
