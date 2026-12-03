using UEssentialsOpenMod.Extensions;
using System;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Localization;
using OpenMod.API.Commands;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Players;
using OpenMod.Unturned.Users;
using UEssentialsOpenMod.Services;
using OpenMod.Core.Permissions;

namespace UEssentialsOpenMod.Modules.Player.Commands
{
    [Command("stamina")]
    [CommandDescription("Toggles infinite stamina for yourself or another player.")]
    [CommandSyntax("[player]")]
    [RegisterCommandPermission("uessentials.stamina")]
    [RegisterCommandPermission("uessentials.stamina.other")]
    public class CommandStamina : UnturnedCommand
    {
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;
        private readonly IUnturnedUserDirectory m_UnturnedUserDirectory;
        private readonly IGodVanishService m_GodVanishService;

        public CommandStamina(
            IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer,
            IUnturnedUserDirectory unturnedUserDirectory,
            IGodVanishService godVanishService,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_StringLocalizer = stringLocalizer;
            m_UnturnedUserDirectory = unturnedUserDirectory;
            m_GodVanishService = godVanishService;
        }

        protected override async UniTask OnExecuteAsync()
        {
            UnturnedUser? targetUser;

            if (Context.Parameters.Count == 0)
            {
                if (Context.Actor is not UnturnedUser user)
                {
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["CONSOLE_CANNOT_EXECUTE"]);
                    return;
                }

                await CheckPermissionAsync("uessentials.stamina");
                targetUser = user;
            }
            else
            {
                await CheckPermissionAsync("uessentials.stamina.other");
                targetUser = m_UnturnedUserDirectory.FindUser(Context.Parameters[0], OpenMod.API.Users.UserSearchMode.FindByNameOrId) as UnturnedUser;
                if (targetUser == null)
                {
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["PLAYER_NOT_FOUND", Context.Parameters[0]]);
                    return;
                }
            }

            bool newState = m_GodVanishService.ToggleInfiniteStamina(targetUser.SteamId.m_SteamID.ToString());
            
            string statusKey = newState ? "ENABLED" : "DISABLED";
            string status = m_StringLocalizer[statusKey];

            if (targetUser != Context.Actor)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["STAMINA_TOGGLED_OTHER", targetUser.DisplayName, status]);
                await targetUser.PrintHintAsync(m_StringLocalizer["STAMINA_TOGGLED", status]);
            }
            else
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["STAMINA_TOGGLED", status]);
            }
        }
    }
}
