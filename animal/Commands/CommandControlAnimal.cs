using System;
using Cysharp.Threading.Tasks;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using SDG.Unturned;

namespace AnimalControl.Commands
{
    [Command("controlanimal")]
    [CommandAlias("cow")]
    [CommandAlias("animal")]
    [CommandDescription("Spawns an animal and takes control over it with WASD + LMB attack.")]
    [CommandSyntax("[animalId]")]
    public class CommandControlAnimal : UnturnedCommand
    {
        public CommandControlAnimal(IServiceProvider serviceProvider) : base(serviceProvider)
        {
        }

        protected override async UniTask OnExecuteAsync()
        {
            if (Context.Actor is not UnturnedUser unturnedUser)
            {
                await Context.Actor.PrintMessageAsync("This command can only be used by players.");
                return;
            }

            // Switch to Unity main game thread before interacting with GameObjects / Unturned APIs
            await UniTask.SwitchToMainThread();

            var player = unturnedUser.Player.Player;
            if (player == null || player.life.isDead)
            {
                await Context.Actor.PrintMessageAsync("Cannot use while dead.");
                return;
            }

            ushort animalId = 6; // Default: Cow (ID 6 in Unturned)
            if (Context.Parameters.Count > 0)
            {
                string firstParam = await Context.Parameters.GetAsync<string>(0);
                if (firstParam.Equals("stop", StringComparison.OrdinalIgnoreCase))
                {
                    AnimalControlPlugin.Instance?.StopControl(player);
                    await Context.Actor.PrintMessageAsync("Animal control stopped.");
                    return;
                }

                if (!ushort.TryParse(firstParam, out animalId))
                {
                    await Context.Actor.PrintMessageAsync($"Invalid animal ID specified. Using default (Cow - 6).");
                    animalId = 6;
                }
            }

            // Verify animal asset exists
            if (Assets.find(EAssetType.ANIMAL, animalId) is not AnimalAsset asset)
            {
                await Context.Actor.PrintMessageAsync($"Animal ID {animalId} not found in game assets.");
                return;
            }

            bool success = AnimalControlPlugin.Instance?.StartControl(player, animalId) ?? false;
            if (success)
            {
                await Context.Actor.PrintMessageAsync($"Controlling {asset.animalName} (ID: {animalId})! WASD to move, Shift to sprint, LMB/Space to attack, /stopanimal to exit.");
            }
            else
            {
                await Context.Actor.PrintMessageAsync("Failed to spawn or take control of the animal.");
            }
        }
    }
}
