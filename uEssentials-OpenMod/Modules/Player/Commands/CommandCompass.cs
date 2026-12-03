#nullable enable
using UEssentialsOpenMod.Extensions;
using Cysharp.Threading.Tasks;
using OpenMod.API.Commands;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using SDG.Unturned;
using System;
using System.Linq;
using Microsoft.Extensions.Localization;
using OpenMod.API.Users;
using OpenMod.Core.Permissions;
using UnityEngine;

namespace UEssentialsOpenMod.Modules.Player.Commands
{
    [Command("compass")]
    [CommandDescription("Points your compass to a player")]
    [RegisterCommandPermission("uessentials.compass")]
    public class CommandCompass : UnturnedCommand
    {
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;
        private readonly IUnturnedUserDirectory m_UnturnedUserDirectory;

        public CommandCompass(
            IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer,
            IUnturnedUserDirectory unturnedUserDirectory,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_StringLocalizer = stringLocalizer;
            m_UnturnedUserDirectory = unturnedUserDirectory;
        }

        protected override async UniTask OnExecuteAsync()
        {
            var user = Context.Actor as UnturnedUser;
            if (user == null)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["CONSOLE_CANNOT_EXECUTE"]);
                return;
            }

            if (Context.Parameters.Count == 0)
            {
                throw new CommandWrongUsageException(Context);
            }

            await CheckPermissionAsync("uessentials.compass");

            var targetName = Context.Parameters[0];
            var targetUser = m_UnturnedUserDirectory.FindUser(targetName, UserSearchMode.FindByName) as UnturnedUser;

            if (targetUser == null)
            {
                await user.PrintHintAsync(m_StringLocalizer["PLAYER_NOT_FOUND", targetName]);
                return;
            }

            await UniTask.SwitchToMainThread();

            var targetPosition = targetUser.Player.Player.transform.position;
            user.Player.Player.quests.replicateSetMarker(true, targetPosition, targetUser.DisplayName);

            await user.PrintHintAsync(m_StringLocalizer["COMPASS_TARGET", targetUser.DisplayName]);
        }
    }
}
