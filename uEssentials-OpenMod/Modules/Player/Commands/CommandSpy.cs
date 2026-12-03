#nullable enable
using UEssentialsOpenMod.Extensions;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Localization;
using OpenMod.API.Commands;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using System.Collections.Generic;
using SDG.Unturned;
using System;
using OpenMod.Core.Permissions;
using UEssentialsOpenMod.Services;

namespace UEssentialsOpenMod.Modules.Player.Commands
{
    [Command("spypm")]
    [CommandDescription("Allows you to see private messages.")]
    [RegisterCommandPermission("uessentials.spy")]
    public class CommandSpy : UnturnedCommand
    {
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;
        private readonly IPrivateMessageService m_PrivateMessageService;

        public CommandSpy(
            IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer,
            IPrivateMessageService privateMessageService,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_StringLocalizer = stringLocalizer;
            m_PrivateMessageService = privateMessageService;
        }

        protected override async UniTask OnExecuteAsync()
        {
            if (Context.Actor is not UnturnedUser user)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["CONSOLE_CANNOT_EXECUTE"]);
                return;
            }

            await CheckPermissionAsync("uessentials.spy");

            var steamId = user.Id;

            if (m_PrivateMessageService.ToggleSpyMode(steamId))
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["SPY_MODE_ON"]);
            }
            else
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["SPY_MODE_OFF"]);
            }
        }
    }
}



