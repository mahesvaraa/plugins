#nullable enable
using UEssentialsOpenMod.Extensions;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Localization;
using OpenMod.API.Commands;
using OpenMod.API.Users;
using OpenMod.Core.Commands;
using OpenMod.Core.Permissions;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using System;
using UEssentialsOpenMod.Commands;

namespace UEssentialsOpenMod.Modules.Player.Commands
{
    [Command("tphere")]
    [CommandDescription("Teleports a player to your position.")]
    [RegisterCommandPermission("uessentials.tphere")]
    public class CommandTpHere : UnturnedCommand
    {
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;
        private readonly IUnturnedUserDirectory m_UnturnedUserDirectory;

        public CommandTpHere(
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

            if (Context.Parameters.Count != 1)
            {
                throw new CommandWrongUsageException(Context);
            }

            await CheckPermissionAsync("uessentials.tphere");

            string targetName = Context.Parameters[0];
            var target = m_UnturnedUserDirectory.FindUser(targetName, UserSearchMode.FindByNameOrId) as UnturnedUser;

            if (target == null)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["PLAYER_NOT_FOUND", targetName]);
                return;
            }

            await UniTask.SwitchToMainThread();
            CommandBack.SetPreviousPosition(target.SteamId.m_SteamID, target.Player.Player.transform.position);
            target.Player.Player.teleportToLocationUnsafe(user.Player.Player.transform.position, user.Player.Player.transform.rotation.eulerAngles.y);

            await Context.Actor.PrintHintAsync(m_StringLocalizer["TPHERE_SUCCESS", target.DisplayName]);
            await target.PrintHintAsync(m_StringLocalizer["TELEPORTED_TO_PLAYER", user.DisplayName]);
        }
    }
}
