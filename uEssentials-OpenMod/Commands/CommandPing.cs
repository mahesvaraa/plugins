#nullable enable
using UEssentialsOpenMod.Extensions;
using OpenMod.Unturned.Commands;
using OpenMod.Core.Commands;
using Cysharp.Threading.Tasks;
using System;
using OpenMod.Unturned.Users;
using Microsoft.Extensions.Localization;
using OpenMod.API.Users;
using OpenMod.Core.Permissions;
using SDG.Unturned;

namespace UEssentialsOpenMod.Commands
{
    [Command("ping")]
    [CommandDescription("Shows your ping.")]
    [RegisterCommandPermission("uessentials.ping")]
    [RegisterCommandPermission("uessentials.ping.other")]
    public class CommandPing : UnturnedCommand
    {
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;
        private readonly IUnturnedUserDirectory m_UnturnedUserDirectory;

        public CommandPing(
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
                if (Context.Actor is not UnturnedUser user)
                {
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["CONSOLE_CANNOT_EXECUTE"]);
                    return;
                }

                await CheckPermissionAsync("uessentials.ping");

                await UniTask.SwitchToMainThread();
                var ping = (int)(user.Player.Player.channel.owner.ping * 1000);
                await Context.Actor.PrintHintAsync(m_StringLocalizer["PING", ping]);
            }
            else
            {
                await CheckPermissionAsync("uessentials.ping.other");
                var targetName = Context.Parameters[0];
                var targetUser = m_UnturnedUserDirectory.FindUser(targetName, UserSearchMode.FindByNameOrId) as UnturnedUser;
                if (targetUser == null)
                {
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["PLAYER_NOT_FOUND", targetName]);
                    return;
                }

                await UniTask.SwitchToMainThread();
                var ping = (int)(targetUser.Player.Player.channel.owner.ping * 1000);
                await Context.Actor.PrintHintAsync(m_StringLocalizer["PING_OTHER", targetUser.DisplayName, ping]);
            }
        }
    }
}


