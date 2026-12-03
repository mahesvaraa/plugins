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
using UEssentialsOpenMod.Services;

namespace UEssentialsOpenMod.Modules.Player.Commands
{
    [Command("god")]
    [CommandDescription("Toggles god mode for yourself or another player.")]
    [RegisterCommandPermission("uessentials.god")]
    [RegisterCommandPermission("uessentials.god.other")]
    public class CommandGod : UnturnedCommand
    {
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;
        private readonly IUnturnedUserDirectory m_UnturnedUserDirectory;
        private readonly IGodVanishService m_GodVanishService;

        public CommandGod(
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

                await CheckPermissionAsync("uessentials.god");
                targetUser = user;
            }
            else
            {
                await CheckPermissionAsync("uessentials.god.other");
                var targetName = Context.Parameters[0];
                targetUser = m_UnturnedUserDirectory.FindUser(targetName, UserSearchMode.FindByNameOrId) as UnturnedUser;

                if (targetUser == null)
                {
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["PLAYER_NOT_FOUND", targetName]);
                    return;
                }
            }

            var steamId = targetUser.SteamId.m_SteamID.ToString();
            bool isGod = m_GodVanishService.ToggleGodMode(steamId);

            if (isGod)
            {
                await UniTask.SwitchToMainThread();
                var player = targetUser.Player.Player;
                player.life.askHeal(100, true, true);
                player.life.serverModifyFood(100);
                player.life.serverModifyWater(100);
                player.life.serverModifyVirus(100);
                player.life.serverSetBleeding(false);
                player.life.serverSetLegsBroken(false);

                await Context.Actor.PrintHintAsync(targetUser == Context.Actor 
                    ? m_StringLocalizer["GOD_ENABLED"] 
                    : m_StringLocalizer["GOD_ENABLED_OTHER", targetUser.DisplayName]);
            }
            else
            {
                await Context.Actor.PrintHintAsync(targetUser == Context.Actor 
                    ? m_StringLocalizer["GOD_DISABLED"] 
                    : m_StringLocalizer["GOD_DISABLED_OTHER", targetUser.DisplayName]);
            }
        }
    }
}



