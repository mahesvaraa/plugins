using UEssentialsOpenMod.Extensions;
using System;
using System.Threading.Tasks;
using Microsoft.Extensions.Localization;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Players;
using OpenMod.Unturned.Users;
using SDG.Unturned;

using Cysharp.Threading.Tasks;

namespace UEssentialsOpenMod.Commands
{
    [Command("trash")]
    [CommandDescription("Opens a virtual trash bin. Items put here will be destroyed.")]
    public class CommandTrash : UnturnedCommand
    {
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;

        public CommandTrash(
            IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_StringLocalizer = stringLocalizer;
        }

        protected override async UniTask OnExecuteAsync()
        {
            var unturnedPlayer = (Context.Actor as UnturnedUser)?.Player ?? (Context.Actor as UnturnedPlayer);
            if (unturnedPlayer == null)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["common:player_only"]);
                return;
            }

            var player = unturnedPlayer.Player;

            await UniTask.SwitchToMainThread();

            // Create a temporary storage
            var trash = new Items(PlayerInventory.STORAGE);
            trash.resize(8, 8); // Large trash bin

            player.inventory.updateItems(PlayerInventory.STORAGE, trash);
            player.inventory.sendStorage();
            
            await UniTask.SwitchToThreadPool();
            
            await unturnedPlayer.PrintHintAsync(m_StringLocalizer["trash:opened"]);
        }
    }
}
