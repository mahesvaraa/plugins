#nullable enable
using UEssentialsOpenMod.Extensions;
using OpenMod.API.Commands;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using System.Linq;
using System;
using Microsoft.Extensions.Localization;
using UEssentialsOpenMod.Services;
using Cysharp.Threading.Tasks;
using OpenMod.Core.Permissions;

namespace UEssentialsOpenMod.Commands
{
    [Command("msg")]
    [CommandAlias("message")]
    [CommandAlias("tell")]
    [CommandAlias("pm")]
    [CommandDescription("Sends a private message to a player.")]
    [RegisterCommandPermission("uessentials.msg")]
    public class CommandMsg : UnturnedCommand
    {
        private readonly IPrivateMessageService m_PrivateMessageService;
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;

        public CommandMsg(
            IPrivateMessageService privateMessageService,
            IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_PrivateMessageService = privateMessageService;
            m_StringLocalizer = stringLocalizer;
        }

        protected override async UniTask OnExecuteAsync()
        {
            if (Context.Actor is not UnturnedUser sender)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["CONSOLE_CANNOT_EXECUTE"]);
                return;
            }

            await CheckPermissionAsync("uessentials.msg");

            if (Context.Parameters.Count < 2)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["MSG_USAGE"]);
                return;
            }

            var targetPlayerName = Context.Parameters[0];
            var message = string.Join(" ", Context.Parameters.Skip(1));

            await m_PrivateMessageService.SendPrivateMessage(sender, targetPlayerName, message);
        }
    }
}



