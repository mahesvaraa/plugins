#nullable enable
using UEssentialsOpenMod.Extensions;
using OpenMod.API.Commands;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using System;
using Microsoft.Extensions.Localization;
using UEssentialsOpenMod.Services;
using Cysharp.Threading.Tasks;
using OpenMod.Core.Permissions;

namespace UEssentialsOpenMod.Commands
{
    [Command("reply")]
    [CommandAlias("r")]
    [CommandDescription("Replies to the last private message received.")]
    [RegisterCommandPermission("uessentials.msg")]
    public class CommandReply : UnturnedCommand
    {
        private readonly IPrivateMessageService m_PrivateMessageService;
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;

        public CommandReply(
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

            if (Context.Parameters.Count < 1)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["REPLY_USAGE"]);
                return;
            }

            var lastSenderId = m_PrivateMessageService.GetLastSenderId(sender);

            if (string.IsNullOrEmpty(lastSenderId))
            {
                await sender.PrintHintAsync(m_StringLocalizer["NOBODY_TO_REPLY"]);
                return;
            }

            var message = string.Join(" ", Context.Parameters);

            await m_PrivateMessageService.ReplyPrivateMessage(sender, message);
        }
    }
}



