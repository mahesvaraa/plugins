#nullable enable
using UEssentialsOpenMod.Extensions;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Localization;
using OpenMod.API.Users;
using OpenMod.Core.Commands;
using OpenMod.Core.Permissions;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using SDG.Unturned;
using System;
using System.Linq;

namespace UEssentialsOpenMod.Modules.Item.Commands
{
    [Command("repair")]
    [CommandAlias("fix")]
    [CommandDescription("Repair all items in your inventory.")]
    [RegisterCommandPermission("uessentials.repair")]
    [RegisterCommandPermission("uessentials.repair.other")]
    public class CommandRepair : UnturnedCommand
    {
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;
        private readonly IUnturnedUserDirectory m_UnturnedUserDirectory;

        public CommandRepair(
            IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer,
            IUnturnedUserDirectory unturnedUserDirectory,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_StringLocalizer = stringLocalizer;
            m_UnturnedUserDirectory = unturnedUserDirectory;
        }

        protected override async UniTask OnExecuteAsync()
        {
            UnturnedUser targetUser;

            if (Context.Parameters.Count == 0)
            {
                if (Context.Actor is not UnturnedUser user)
                {
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["CONSOLE_CANNOT_EXECUTE"]);
                    return;
                }

                await CheckPermissionAsync("uessentials.repair");
                targetUser = user;
            }
            else
            {
                await CheckPermissionAsync("uessentials.repair.other");
                var targetName = Context.Parameters[0];
                var foundUser = m_UnturnedUserDirectory.FindUser(targetName, UserSearchMode.FindByNameOrId) as UnturnedUser;

                if (foundUser == null)
                {
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["PLAYER_NOT_FOUND", targetName]);
                    return;
                }

                targetUser = foundUser;
            }

            await UniTask.SwitchToMainThread();
            var player = targetUser.Player.Player;
            var inventory = player.inventory;

            for (byte page = 0; page < PlayerInventory.PAGES; page++)
            {
                var items = inventory.getItemCount(page);
                for (byte i = 0; i < items; i++)
                {
                    var itemJar = inventory.getItem(page, i);
                    if (itemJar != null && itemJar.item.quality < 100)
                    {
                        inventory.sendUpdateQuality(page, itemJar.x, itemJar.y, 100);
                    }

                    // Repair barrel attachment durability if it's a gun
                    if (itemJar?.item.metadata != null && itemJar.item.metadata.Length >= 18)
                    {
                        // metadata[6] and [7] are barrel ID, metadata[16] is barrel durability
                        if (itemJar.item.metadata[16] < 100)
                        {
                            itemJar.item.metadata[16] = 100;
                            inventory.sendUpdateQuality(page, itemJar.x, itemJar.y, 100); // Trigger update
                        }
                    }
                }
            }

            if (targetUser == Context.Actor)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["ALL_REPAIRED"]);
            }
            else
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["ALL_REPAIRED_OTHER", targetUser.DisplayName]);
                await targetUser.PrintHintAsync(m_StringLocalizer["ALL_REPAIRED"]);
            }
        }
    }
}



