#nullable enable
using UEssentialsOpenMod.Extensions;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Localization;
using OpenMod.API.Commands;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using SDG.Unturned;
using System;
using OpenMod.Core.Permissions;

namespace UEssentialsOpenMod.Modules.Player.Commands
{
    [Command("suicide")]
    [CommandDescription("Kill yourself")]
    [RegisterCommandPermission("uessentials.suicide")]
    public class CommandSuicide : UnturnedCommand
    {
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;

        public CommandSuicide(IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer, IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_StringLocalizer = stringLocalizer;
        }

        protected override async UniTask OnExecuteAsync()
        {
            if (Context.Actor is not UnturnedUser user)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["CONSOLE_CANNOT_EXECUTE"]);
                return;
            }

            await CheckPermissionAsync("uessentials.suicide");
            await UniTask.SwitchToMainThread();

            user.Player.Player.life.ReceiveSuicideRequest();

            await Context.Actor.PrintHintAsync(m_StringLocalizer["SUICIDE_MESSAGE"]);
        }
    }
}



