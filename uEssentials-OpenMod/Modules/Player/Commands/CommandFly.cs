#nullable enable
using UEssentialsOpenMod.Extensions;
using Cysharp.Threading.Tasks;
using System;
using System.Linq;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Localization;
using OpenMod.API.Commands;
using OpenMod.API.Users;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using SDG.Unturned;
using OpenMod.Core.Permissions;
using UEssentialsOpenMod.Configuration;

namespace UEssentialsOpenMod.Modules.Player.Commands
{
    [Command("fly")]
    [CommandDescription("Toggles fly mode for yourself or another player.")]
    [RegisterCommandPermission("uessentials.fly")]
    [RegisterCommandPermission("uessentials.fly.other")]
    [CommandAlias("f")]
    public class CommandFly : UnturnedCommand
    {
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;
        private readonly IConfiguration m_Configuration;
        private readonly IUnturnedUserDirectory m_UnturnedUserDirectory;

        public CommandFly(
            IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer,
            IConfiguration configuration,
            IUnturnedUserDirectory unturnedUserDirectory,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_StringLocalizer = stringLocalizer;
            m_Configuration = configuration;
            m_UnturnedUserDirectory = unturnedUserDirectory;
        }

        protected override async UniTask OnExecuteAsync()
        {
            UnturnedUser? targetUser;

            if (Context.Parameters.Count == 0)
            {
                await CheckPermissionAsync("uessentials.fly");
                if (Context.Actor is not UnturnedUser user)
                {
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["CONSOLE_CANNOT_EXECUTE"]);
                    return;
                }
                targetUser = user;
            }
            else if (Context.Parameters.Count == 1)
            {
                await CheckPermissionAsync("uessentials.fly.other");

                var targetPlayerName = Context.Parameters[0];
                targetUser = m_UnturnedUserDirectory.FindUser(targetPlayerName, UserSearchMode.FindByNameOrId);

                if (targetUser == null)
                {
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["PLAYER_NOT_FOUND", targetPlayerName]);
                    return;
                }
            }
            else
            {
                throw new CommandWrongUsageException(Context);
            }

            await UniTask.SwitchToMainThread();

            var playerMovement = targetUser.Player.Player.movement;
            // In newer Unturned versions, canFly is no longer available in PlayerMovement.
            // We can use pluginGravityMultiplier to achieve a similar effect.
            playerMovement.pluginGravityMultiplier = playerMovement.pluginGravityMultiplier == 0f ? 1f : 0f;

            if (playerMovement.pluginGravityMultiplier == 0f)
            {
                await Context.Actor.PrintHintAsync(targetUser == Context.Actor ? m_StringLocalizer["FLY_ENABLED"] : m_StringLocalizer["FLY_ENABLED_OTHER", targetUser.DisplayName]);
            }
            else
            {
                await Context.Actor.PrintHintAsync(targetUser == Context.Actor ? m_StringLocalizer["FLY_DISABLED"] : m_StringLocalizer["FLY_DISABLED_OTHER", targetUser.DisplayName]);
            }
        }
    }
}



