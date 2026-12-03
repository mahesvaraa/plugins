#nullable enable
using UEssentialsOpenMod.Extensions;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Localization;
using OpenMod.API.Commands;
using OpenMod.API.Users;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using OpenMod.Core.Permissions;
using System;

namespace UEssentialsOpenMod.Modules.Player.Commands
{
    [Command("position")]
    [CommandAlias("pos")]
    [CommandDescription("Show your current position.")]
    [RegisterCommandPermission("uessentials.position")]
    [RegisterCommandPermission("uessentials.position.other")]
    public class CommandPosition : UnturnedCommand
    {
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;
        private readonly IUnturnedUserDirectory m_UnturnedUserDirectory;

        public CommandPosition(IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer, IUnturnedUserDirectory unturnedUserDirectory, IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_StringLocalizer = stringLocalizer;
            m_UnturnedUserDirectory = unturnedUserDirectory;
        }

        protected override async UniTask OnExecuteAsync()
        {
            if (Context.Parameters.Count == 0)
            {
                if (Context.Actor is not UnturnedUser user)
                {
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["CONSOLE_CANNOT_EXECUTE"]);
                    return;
                }

                await CheckPermissionAsync("uessentials.position");
                await UniTask.SwitchToMainThread();
                await Context.Actor.PrintHintAsync(m_StringLocalizer["POSITION", 
                    user.Player.Player.transform.position.x,
                    user.Player.Player.transform.position.y,
                    user.Player.Player.transform.position.z]);
            }
            else
            {
                await CheckPermissionAsync("uessentials.position.other");
                var targetPlayerName = Context.Parameters[0];
                var targetPlayer = m_UnturnedUserDirectory.FindUser(targetPlayerName, UserSearchMode.FindByNameOrId) as UnturnedUser;

                if (targetPlayer == null)
                {
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["PLAYER_NOT_FOUND", targetPlayerName]);
                    return;
                }

                await UniTask.SwitchToMainThread();

                await Context.Actor.PrintHintAsync(m_StringLocalizer["POSITION_OTHER", 
                    targetPlayer.DisplayName,
                    targetPlayer.Player.Player.transform.position.x,
                    targetPlayer.Player.Player.transform.position.y,
                    targetPlayer.Player.Player.transform.position.z]);
            }
        }
    }
}



