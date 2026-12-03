#nullable enable
using UEssentialsOpenMod.Extensions;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Localization;
using OpenMod.API.Commands;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using OpenMod.API.Users;
using SDG.Unturned;
using System;
using System.Linq;

using OpenMod.Core.Permissions;

namespace UEssentialsOpenMod.Modules.Player.Commands
{
    [Command("kill")]
    [CommandDescription("Kill a player")]
    [CommandSyntax("<player | *>")]
    [RegisterCommandPermission("uessentials.kill")]
    [RegisterCommandPermission("uessentials.kill.all")]
    public class CommandKill : UnturnedCommand
    {
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;
        private readonly IUnturnedUserDirectory m_UnturnedUserDirectory;

        public CommandKill(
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

            var targetStr = Context.Parameters[0];

            if (targetStr.Equals("*", StringComparison.OrdinalIgnoreCase))
            {
                await CheckPermissionAsync("uessentials.kill.all");
                var players = m_UnturnedUserDirectory.GetOnlineUsers().ToList();
                await UniTask.SwitchToMainThread();
                foreach (var user in players)
                {
                    user.Player.Player.life.askDamage(byte.MaxValue, UnityEngine.Vector3.up, EDeathCause.KILL, ELimb.SKULL, Steamworks.CSteamID.Nil, out EPlayerKill _);
                }

                await Context.Actor.PrintHintAsync(m_StringLocalizer["KILL_ALL"]);
            }
            else
            {
                await CheckPermissionAsync("uessentials.kill");
                var target = m_UnturnedUserDirectory.FindUser(targetStr, UserSearchMode.FindByNameOrId) as UnturnedUser;
                if (target == null)
                {
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["PLAYER_NOT_FOUND", targetStr]);
                    return;
                }

                await UniTask.SwitchToMainThread();
                target.Player.Player.life.askDamage(byte.MaxValue, UnityEngine.Vector3.up, EDeathCause.KILL, ELimb.SKULL, Steamworks.CSteamID.Nil, out EPlayerKill _);
                await Context.Actor.PrintHintAsync(m_StringLocalizer["KILL_PLAYER", target.DisplayName]);
            }
        }
    }
}



