#nullable enable
using UEssentialsOpenMod.Extensions;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Localization;
using OpenMod.API.Commands;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using OpenMod.API.Users;
using SDG.Unturned;
using System;
using System.Linq;
using OpenMod.Core.Permissions;

namespace UEssentialsOpenMod.Modules.Item.Commands
{
    [Command("clearinventory")]
    [CommandAlias("ci")]
    [CommandDescription("Clear your/player's inventory")]
    [RegisterCommandPermission("uessentials.clearinventory")]
    [RegisterCommandPermission("uessentials.clearinventory.other")]
    [RegisterCommandPermission("uessentials.clearinventory.all")]
    public class CommandClearInventory : UnturnedCommand
    {
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;
        private readonly IUnturnedUserDirectory m_UnturnedUserDirectory;

        public CommandClearInventory(
            IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer,
            IUnturnedUserDirectory unturnedUserDirectory,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_StringLocalizer = stringLocalizer;
            m_UnturnedUserDirectory = unturnedUserDirectory;
        }

        protected override async UniTask OnExecuteAsync()
        {
            if (Context.Parameters.Count == 0)
            {
                if (Context.Actor is not UnturnedUser self)
                {
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["CONSOLE_CANNOT_EXECUTE"]);
                    return;
                }

                await CheckPermissionAsync("uessentials.clearinventory");
                await UniTask.SwitchToMainThread();
                ClearInventory(self);
                await Context.Actor.PrintHintAsync(m_StringLocalizer["INVENTORY_CLEARED"]);
                return;
            }

            var targetParam = Context.Parameters[0];

            if (targetParam.Equals("*", StringComparison.OrdinalIgnoreCase) || targetParam.Equals("all", StringComparison.OrdinalIgnoreCase))
            {
                await CheckPermissionAsync("uessentials.clearinventory.all");
                var users = m_UnturnedUserDirectory.GetOnlineUsers().OfType<UnturnedUser>().ToList();
                await UniTask.SwitchToMainThread();
                foreach (var user in users)
                {
                    ClearInventory(user);
                }
                await Context.Actor.PrintHintAsync(m_StringLocalizer["INVENTORY_CLEARED_ALL"]);
            }
            else
            {
                await CheckPermissionAsync("uessentials.clearinventory.other");
                var target = m_UnturnedUserDirectory.FindUser(targetParam, UserSearchMode.FindByName) as UnturnedUser;
                if (target == null)
                {
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["PLAYER_NOT_FOUND", targetParam]);
                    return;
                }

                await UniTask.SwitchToMainThread();
                ClearInventory(target);
                await Context.Actor.PrintHintAsync(m_StringLocalizer["INVENTORY_CLEARED_PLAYER", target.DisplayName]);
            }
        }

        private void ClearInventory(UnturnedUser user)
    {
        var player = user.Player.Player;
        
        // Dequip first to ensure items are back in inventory pages
        player.equipment.dequip();

        // Clear clothing to resolve visual bugs (items on back/vest)
        player.clothing.askWearBackpack(0, 0, new byte[0], true);
        player.clothing.askWearVest(0, 0, new byte[0], true);
        player.clothing.askWearHat(0, 0, new byte[0], true);
        player.clothing.askWearMask(0, 0, new byte[0], true);
        player.clothing.askWearGlasses(0, 0, new byte[0], true);
        player.clothing.askWearShirt(0, 0, new byte[0], true);
        player.clothing.askWearPants(0, 0, new byte[0], true);

        for (byte page = 0; page < PlayerInventory.PAGES; page++)
        {
            if (page == PlayerInventory.AREA) continue; // Skip area (nearby items)

            var itemCount = player.inventory.getItemCount(page);
            for (byte i = 0; i < itemCount; i++)
            {
                player.inventory.removeItem(page, 0);
            }
        }

        // Sync equipment slots to clear visuals
        player.equipment.sendSlot(0);
        player.equipment.sendSlot(1);
    }
    }
}



