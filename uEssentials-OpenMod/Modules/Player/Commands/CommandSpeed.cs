#nullable enable
using UEssentialsOpenMod.Extensions;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Localization;
using OpenMod.API.Commands;
using OpenMod.API.Users;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using OpenMod.Core.Permissions;
using SDG.Unturned;
using System;
using System.Linq;
using UEssentialsOpenMod.Configuration;

namespace UEssentialsOpenMod.Modules.Player.Commands
{
    [Command("speed")]
    [CommandDescription("Changes the movement speed of yourself or another player.")]
    [RegisterCommandPermission("uessentials.speed")]
    [RegisterCommandPermission("uessentials.speed.other")]
    [CommandAlias("spd")]
    public class CommandSpeed : UnturnedCommand
    {
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;
        private readonly IConfiguration m_Configuration;
        private readonly IUnturnedUserDirectory m_UnturnedUserDirectory;

        public CommandSpeed(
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
            float speedMultiplier;

            if (Context.Parameters.Count == 1)
            {
                if (Context.Actor is not UnturnedUser self)
                {
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["CONSOLE_CANNOT_EXECUTE"]);
                    return;
                }

                await CheckPermissionAsync("uessentials.speed");
                targetUser = self;

                if (!float.TryParse(Context.Parameters[0], out speedMultiplier))
                {
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["INVALID_NUMBER", Context.Parameters[0]]);
                    return;
                }
            }
            else if (Context.Parameters.Count == 2)
            {
                await CheckPermissionAsync("uessentials.speed.other");
                var targetName = Context.Parameters[0];
                targetUser = m_UnturnedUserDirectory.FindUser(targetName, UserSearchMode.FindByNameOrId) as UnturnedUser;

                if (targetUser == null)
                {
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["PLAYER_NOT_FOUND", targetName]);
                    return;
                }

                if (!float.TryParse(Context.Parameters[1], out speedMultiplier))
                {
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["INVALID_NUMBER", Context.Parameters[1]]);
                    return;
                }
            }
            else
            {
                throw new CommandWrongUsageException(Context);
            }

            await UniTask.SwitchToMainThread();

            targetUser.Player.Player.movement.sendPluginSpeedMultiplier(speedMultiplier);
            await Context.Actor.PrintHintAsync(targetUser == Context.Actor 
                ? m_StringLocalizer["SPEED_CHANGED", speedMultiplier] 
                : m_StringLocalizer["SPEED_CHANGED_OTHER", targetUser.DisplayName, speedMultiplier]);
        }
    }
}


