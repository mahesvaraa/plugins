#nullable enable
using Cysharp.Threading.Tasks;
using OpenMod.API.Commands;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using SDG.Unturned;
using System;
using System.Linq;
using Microsoft.Extensions.Localization;
using OpenMod.Core.Permissions;
using UnityEngine;

namespace UEssentialsOpenMod.Modules.World.Commands
{
    [Command("broadcast")]
    [CommandAlias("bc")]
    [CommandDescription("Send a server-wide message")]
    [RegisterCommandPermission("uessentials.broadcast")]
    public class CommandBroadcast : UnturnedCommand
    {
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;
        private readonly IUnturnedUserDirectory m_UnturnedUserDirectory;

        public CommandBroadcast(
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
                throw new CommandWrongUsageException(Context);
            }

            await CheckPermissionAsync("uessentials.broadcast");

            string message = string.Join(" ", Context.Parameters);
            string formattedMessage = m_StringLocalizer["BROADCAST_FORMAT", message];

            await UniTask.SwitchToMainThread();

            ChatManager.say(formattedMessage, Palette.SERVER, true);
        }
    }
}
