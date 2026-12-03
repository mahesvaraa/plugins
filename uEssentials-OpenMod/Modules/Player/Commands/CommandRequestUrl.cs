#nullable enable
using UEssentialsOpenMod.Extensions;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Localization;
using OpenMod.API.Commands;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using System;
using System.Linq;
using OpenMod.API.Users;
using OpenMod.Core.Permissions;

namespace UEssentialsOpenMod.Modules.Player.Commands
{
    [Command("requesturl")]
    [CommandDescription("Send a URL request to a player.")]
    [CommandSyntax("<player> <url> [message]")]
    [RegisterCommandPermission("uessentials.requesturl")]
    public class CommandRequestUrl : UnturnedCommand
    {
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;
        private readonly IUnturnedUserDirectory m_UnturnedUserDirectory;

        public CommandRequestUrl(
            IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer,
            IUnturnedUserDirectory unturnedUserDirectory,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_StringLocalizer = stringLocalizer;
            m_UnturnedUserDirectory = unturnedUserDirectory;
        }

        protected override async UniTask OnExecuteAsync()
        {
            await CheckPermissionAsync("uessentials.requesturl");

            if (Context.Parameters.Count < 2)
            {
                throw new CommandWrongUsageException(Context);
            }

            string targetName = Context.Parameters[0];
            UnturnedUser? targetUser = m_UnturnedUserDirectory.FindUser(targetName, UserSearchMode.FindByNameOrId) as UnturnedUser;

            if (targetUser == null)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["PLAYER_NOT_FOUND", targetName]);
                return;
            }

            string url = Context.Parameters[1];
            string message = Context.Parameters.Count > 2 ? string.Join(" ", Context.Parameters.ToList().Skip(2)) : "Open this URL?";

            await UniTask.SwitchToMainThread();
            targetUser.Player.Player.sendBrowserRequest(message, url);
            
            await Context.Actor.PrintHintAsync(m_StringLocalizer["REQUESTURL_SENT", targetUser.DisplayName, url]);
        }
    }
}
