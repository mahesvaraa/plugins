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
    [Command("online")]
    [CommandDescription("View the number of online players")]
    [RegisterCommandPermission("uessentials.online")]
    public class CommandOnline : UnturnedCommand
    {
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;

        public CommandOnline(IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer, IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_StringLocalizer = stringLocalizer;
        }

        protected override async UniTask OnExecuteAsync()
        {
            await CheckPermissionAsync("uessentials.online");

            await UniTask.SwitchToMainThread();
            await Context.Actor.PrintHintAsync(m_StringLocalizer["ONLINE_PLAYERS", Provider.clients.Count, Provider.maxPlayers]);
        }
    }
}



