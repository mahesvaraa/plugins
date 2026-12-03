#nullable enable
using UEssentialsOpenMod.Extensions;
using Cysharp.Threading.Tasks;
using OpenMod.API.Commands;
using OpenMod.API.Eventing;
using OpenMod.API.Ioc;
using OpenMod.API.Plugins;
using OpenMod.Core.Commands;
using OpenMod.Core.Eventing;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Players;
using OpenMod.Unturned.Users;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Localization;
using System;
using System.Linq;
using System.Threading;
using OpenMod.API.Users;

using OpenMod.Core.Permissions;
using UEssentialsOpenMod.API;
using UEssentialsOpenMod.Modules.Player.Services;

namespace UEssentialsOpenMod.Modules.Player.Commands
{
    [Command("freeze")]
    [CommandDescription("Freezes or unfreezes a player.")]
    [RegisterCommandPermission("uessentials.freeze")]
    [RegisterCommandPermission("uessentials.freeze.other")]
    [RegisterCommandPermission("uessentials.freeze.all")]
    [CommandAlias("frz")]
    public class CommandFreeze : UnturnedCommand
    {
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;
        private readonly IConfiguration m_Configuration;
        private readonly IUnturnedUserDirectory m_UnturnedUserDirectory;
        private readonly IFreezeManager m_FreezeManager;

        public CommandFreeze(
            IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer,
            IConfiguration configuration,
            IUnturnedUserDirectory unturnedUserDirectory,
            IFreezeManager freezeManager,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_StringLocalizer = stringLocalizer;
            m_Configuration = configuration;
            m_UnturnedUserDirectory = unturnedUserDirectory;
            m_FreezeManager = freezeManager;
        }

        protected override async UniTask OnExecuteAsync()
        {
            UnturnedUser? targetUser;

            if (Context.Parameters.Count == 0)
            {
                throw new CommandWrongUsageException(Context);
            }
            else if (Context.Parameters.Count == 1)
            {
                if (Context.Parameters[0].Equals("*", StringComparison.OrdinalIgnoreCase))
                {
                    await CheckPermissionAsync("uessentials.freeze.all");

                    var frozenPlayers = m_FreezeManager.GetFrozenPlayers();
                    var onlinePlayers = m_UnturnedUserDirectory.GetOnlineUsers().ToList();

                    await UniTask.SwitchToMainThread();

                    foreach (var player in onlinePlayers)
                    {
                        if (player is UnturnedUser uPlayer && !frozenPlayers.Contains(uPlayer.SteamId.m_SteamID))
                        {
                            await m_FreezeManager.FreezePlayerAsync(uPlayer.Player);
                            await Context.Actor.PrintHintAsync(m_StringLocalizer["FROZEN_SENDER", uPlayer.DisplayName]);
                        }
                    }
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["FROZEN_ALL"]);
                    return;
                }

                await CheckPermissionAsync("uessentials.freeze.other");

                var targetPlayerName = Context.Parameters[0];
                targetUser = m_UnturnedUserDirectory.FindUser(targetPlayerName, UserSearchMode.FindByNameOrId) as UnturnedUser;

                if (targetUser == null)
                {
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["PLAYER_NOT_FOUND", targetPlayerName]);
                    return;
                }
            }
            else
            {
                throw new CommandWrongUsageException(Context);
            }

            await UniTask.SwitchToMainThread();

            var isFrozen = m_FreezeManager.IsFrozen(targetUser.Player);
            if (isFrozen)
            {
                await m_FreezeManager.UnfreezePlayerAsync(targetUser.Player);
                await Context.Actor.PrintHintAsync(m_StringLocalizer["UNFROZEN_SENDER", targetUser.DisplayName]);
                await targetUser.PrintHintAsync(m_StringLocalizer["UNFROZEN_TARGET"]);
            }
            else
            {
                await m_FreezeManager.FreezePlayerAsync(targetUser.Player);
                await Context.Actor.PrintHintAsync(m_StringLocalizer["FROZEN_SENDER", targetUser.DisplayName]);
                await targetUser.PrintHintAsync(m_StringLocalizer["FROZEN_TARGET"]);
            }
        }
    }
}


