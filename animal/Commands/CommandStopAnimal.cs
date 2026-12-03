using System;
using Cysharp.Threading.Tasks;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;

namespace AnimalControl.Commands
{
    [Command("stopanimal")]
    [CommandAlias("uncow")]
    [CommandDescription("Stops controlling the animal and restores player movement.")]
    public class CommandStopAnimal : UnturnedCommand
    {
        public CommandStopAnimal(IServiceProvider serviceProvider) : base(serviceProvider)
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
            if (player == null)
            {
                return;
            }

            if (AnimalControlPlugin.Instance != null && AnimalControlPlugin.Instance.IsControlling(player))
            {
                AnimalControlPlugin.Instance.StopControl(player);
                await Context.Actor.PrintMessageAsync("Animal control stopped. Movement restored.");
            }
            else
            {
                await Context.Actor.PrintMessageAsync("You are not currently controlling an animal.");
            }
        }
    }
}
