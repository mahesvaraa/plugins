using UEssentialsOpenMod.Extensions;
using System;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Localization;
using OpenMod.API.Commands;
using OpenMod.Core.Commands;
using OpenMod.Core.Permissions;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Players;
using OpenMod.Unturned.Users;
using OpenMod.API.Users;
using UEssentialsOpenMod.Services;

namespace UEssentialsOpenMod.Modules.Player.Commands
{
    [Command("keepinventory")]
    [CommandAlias("keepinv")]
    [CommandDescription("Toggles keep inventory on death.")]
    [CommandSyntax("[player]")]
    [RegisterCommandPermission("uessentials.keepinventory")]
    public class CommandKeepInventory : UnturnedCommand
    {
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;
        private readonly IGodVanishService m_GodVanishService;
        private readonly IUnturnedUserDirectory m_UnturnedUserDirectory;

        public CommandKeepInventory(
            IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer,
            IGodVanishService godVanishService,
            IUnturnedUserDirectory unturnedUserDirectory,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_StringLocalizer = stringLocalizer;
            m_GodVanishService = godVanishService;
            m_UnturnedUserDirectory = unturnedUserDirectory;
        }

        protected override async UniTask OnExecuteAsync()
        {
            UnturnedUser target;

            if (Context.Parameters.Count == 0)
            {
                target = Context.Actor as UnturnedUser;
                if (target == null)
                {
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["PLAYER_CANNOT_EXECUTE"]);
                    return;
                }
            }
            else
            {
                target = m_UnturnedUserDirectory.FindUser(Context.Parameters[0], OpenMod.API.Users.UserSearchMode.FindByNameOrId) as UnturnedUser;
                if (target == null)
                {
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["PLAYER_NOT_FOUND", Context.Parameters[0]]);
                    return;
                }
            }

            bool newState = m_GodVanishService.ToggleKeepInventory(target.SteamId.ToString());
            string status = newState ? m_StringLocalizer["ENABLED"] : m_StringLocalizer["DISABLED"];

            if (target == Context.Actor)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["KEEP_INVENTORY_TOGGLED", status]);
            }
            else
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["KEEP_INVENTORY_TOGGLED_OTHER", target.DisplayName, status]);
                await target.PrintHintAsync(m_StringLocalizer["KEEP_INVENTORY_TOGGLED", status]);
            }
        }
    }
}
