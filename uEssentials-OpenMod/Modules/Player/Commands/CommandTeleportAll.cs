#nullable enable
using UEssentialsOpenMod.Extensions;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Localization;
using OpenMod.API.Commands;
using OpenMod.API.Users;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using System;
using System.Linq;
using UnityEngine;
using UEssentialsOpenMod.Configuration;
using OpenMod.Core.Permissions;

namespace UEssentialsOpenMod.Modules.Player.Commands
{
    [Command("teleportall")]
    [CommandDescription("Teleports all players to a player or coordinates.")]
    [RegisterCommandPermission("uessentials.teleportall")]
    [CommandAlias("tpall")]
    public class CommandTeleportAll : UnturnedCommand
    {
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;
        private readonly IConfiguration m_Configuration;
        private readonly IUnturnedUserDirectory m_UnturnedUserDirectory;

        public CommandTeleportAll(
            IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer,
            IConfiguration configuration,
            IUnturnedUserDirectory unturnedUserDirectory,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_StringLocalizer = stringLocalizer;
            m_Configuration = configuration;
            m_UnturnedUserDirectory = unturnedUserDirectory;
        }

        protected override async UniTask OnExecuteAsync()
        {
            var user = Context.Actor as UnturnedUser;

            await CheckPermissionAsync("uessentials.teleportall");

            var onlinePlayers = m_UnturnedUserDirectory.GetOnlineUsers().OfType<UnturnedUser>().ToList();

            if (onlinePlayers.Count == 0)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["TELEPORT_ALL_NO_PLAYERS"]);
                return;
            }

            switch (Context.Parameters.Count)
            {
                case 0: // /tpall (teleport all to sender's position)
                    {
                        if (user == null)
                        {
                            await Context.Actor.PrintHintAsync(m_StringLocalizer["CONSOLE_CANNOT_EXECUTE"]);
                            return;
                        }

                        await UniTask.SwitchToMainThread();

                        Vector3 senderPosition = user.Player.Player.transform.position;
                        foreach (var player in onlinePlayers)
                        {
                            UEssentialsOpenMod.Commands.CommandBack.SetPreviousPosition(player.SteamId.m_SteamID, player.Player.Player.transform.position);
                            player.Player.Player.teleportToLocationUnsafe(senderPosition, user.Player.Player.transform.rotation.eulerAngles.y);
                        }
                        await Context.Actor.PrintHintAsync(m_StringLocalizer["TELEPORTED_ALL_YOU"]);
                        break;
                    }
                case 1: // /tpall <player>
                    {
                        string targetPlayerName = Context.Parameters[0];
                        UnturnedUser? targetPlayer = m_UnturnedUserDirectory.FindUser(targetPlayerName, UserSearchMode.FindByNameOrId) as UnturnedUser;

                        if (targetPlayer == null)
                        {
                            await Context.Actor.PrintHintAsync(m_StringLocalizer["PLAYER_NOT_FOUND", targetPlayerName]);
                            return;
                        }

                        await UniTask.SwitchToMainThread();

                        Vector3 targetPosition = targetPlayer.Player.Player.transform.position;
                        foreach (var player in onlinePlayers)
                        {
                            UEssentialsOpenMod.Commands.CommandBack.SetPreviousPosition(player.SteamId.m_SteamID, player.Player.Player.transform.position);
                            player.Player.Player.teleportToLocationUnsafe(targetPosition, targetPlayer.Player.Player.transform.rotation.eulerAngles.y);
                        }
                        await Context.Actor.PrintHintAsync(m_StringLocalizer["TELEPORTED_ALL_PLAYER", targetPlayer.DisplayName]);
                        break;
                    }
                case 3: // /tpall <x> <y> <z>
                    {
                        if (!float.TryParse(Context.Parameters[0], out float x) ||
                            !float.TryParse(Context.Parameters[1], out float y) ||
                            !float.TryParse(Context.Parameters[2], out float z))
                        {
                            await Context.Actor.PrintHintAsync(m_StringLocalizer["INVALID_COORDS", Context.Parameters[0], Context.Parameters[1], Context.Parameters[2]]);
                            return;
                        }

                        await UniTask.SwitchToMainThread();

                        Vector3 targetPos = new Vector3(x, y, z);
                        foreach (var player in onlinePlayers)
                        {
                            UEssentialsOpenMod.Commands.CommandBack.SetPreviousPosition(player.SteamId.m_SteamID, player.Player.Player.transform.position);
                            player.Player.Player.teleportToLocationUnsafe(targetPos, 0f);
                        }
                        await Context.Actor.PrintHintAsync(m_StringLocalizer["TELEPORTED_ALL_COORDS", x, y, z]);
                        break;
                    }
                default:
                    throw new CommandWrongUsageException(Context);
            }
        }
    }
}

