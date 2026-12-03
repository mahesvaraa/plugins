using UEssentialsOpenMod.Extensions;
using System;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Localization;
using OpenMod.API.Commands;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Players;
using OpenMod.Unturned.Users;
using OpenMod.API.Users;
using OpenMod.Core.Permissions;
using UnityEngine;

namespace UEssentialsOpenMod.Modules.Player.Commands
{
    [Command("switchposition")]
    [CommandAlias("swpos")]
    [CommandDescription("Switches positions between two players.")]
    [CommandSyntax("<player1> <player2>")]
    [RegisterCommandPermission("uessentials.switchposition")]
    public class CommandSwitchPosition : UnturnedCommand
    {
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;
        private readonly IUnturnedUserDirectory m_UnturnedUserDirectory;

        public CommandSwitchPosition(
            IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer,
            IUnturnedUserDirectory unturnedUserDirectory,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_StringLocalizer = stringLocalizer;
            m_UnturnedUserDirectory = unturnedUserDirectory;
        }

        protected override async UniTask OnExecuteAsync()
        {
            if (Context.Parameters.Count < 1)
            {
                throw new CommandWrongUsageException(Context);
            }

            await CheckPermissionAsync("uessentials.switchposition");

            UnturnedUser? user1;
            UnturnedUser? user2;

            if (Context.Parameters.Count == 1)
            {
                user1 = Context.Actor as UnturnedUser;
                if (user1 == null)
                {
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["PLAYER_CANNOT_EXECUTE"]);
                    return;
                }

                user2 = m_UnturnedUserDirectory.FindUser(Context.Parameters[0], OpenMod.API.Users.UserSearchMode.FindByNameOrId) as UnturnedUser;
            }
            else
            {
                user1 = m_UnturnedUserDirectory.FindUser(Context.Parameters[0], OpenMod.API.Users.UserSearchMode.FindByNameOrId) as UnturnedUser;
                user2 = m_UnturnedUserDirectory.FindUser(Context.Parameters[1], OpenMod.API.Users.UserSearchMode.FindByNameOrId) as UnturnedUser;
            }

            if (user1 == null)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["PLAYER_NOT_FOUND", Context.Parameters[0]]);
                return;
            }

            if (user2 == null)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["PLAYER_NOT_FOUND", Context.Parameters.Count == 1 ? Context.Parameters[0] : Context.Parameters[1]]);
                return;
            }

            if (user1 == user2)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["SWITCHPOS_SAME_PLAYER"]);
                return;
            }

            var p1 = user1.Player.Player;
            var p2 = user2.Player.Player;

            Vector3 pos1 = p1.transform.position;
            float yaw1 = p1.transform.rotation.eulerAngles.y;

            Vector3 pos2 = p2.transform.position;
            float yaw2 = p2.transform.rotation.eulerAngles.y;

            await UniTask.SwitchToMainThread();

            p1.teleportToLocation(pos2, yaw2);
            p2.teleportToLocation(pos1, yaw1);

            await UniTask.SwitchToThreadPool();

            await Context.Actor.PrintHintAsync(m_StringLocalizer["SWITCHPOS_SUCCESS", user1.DisplayName, user2.DisplayName]);
            await user1.PrintHintAsync(m_StringLocalizer["SWITCHPOS_NOTIFY", user2.DisplayName]);
            await user2.PrintHintAsync(m_StringLocalizer["SWITCHPOS_NOTIFY", user1.DisplayName]);
        }
    }
}
