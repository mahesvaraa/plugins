#nullable enable
using UEssentialsOpenMod.Extensions;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Localization;
using OpenMod.API.Commands;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using OpenMod.Core.Permissions;
using System;

namespace UEssentialsOpenMod.Modules.Player.Commands
{
    [Command("systemtime")]
    [CommandAlias("stime")]
    [CommandDescription("Show system time.")]
    [RegisterCommandPermission("uessentials.systemtime")]
    public class CommandSystemTime : UnturnedCommand
    {
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;

        public CommandSystemTime(IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer, IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_StringLocalizer = stringLocalizer;
        }

        protected override async UniTask OnExecuteAsync()
        {
            await CheckPermissionAsync("uessentials.systemtime");

            await Context.Actor.PrintHintAsync(m_StringLocalizer["SYSTEM_TIME", DateTime.Now.ToString("HH:mm:ss")]);
        }
    }
}


