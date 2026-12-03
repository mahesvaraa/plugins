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
using SDG.Unturned;
using System;
using System.Linq;
using UnityEngine;
using UEssentialsOpenMod.Configuration;
using UEssentialsOpenMod.Commands;
using OpenMod.Core.Permissions;

namespace UEssentialsOpenMod.Modules.Player.Commands
{
    [Command("teleport")]
    [CommandDescription("Teleports a player to another player or coordinates.")]
    [RegisterCommandPermission("uessentials.teleport")]
    [RegisterCommandPermission("uessentials.teleport.other")]
    [CommandAlias("tp")]
    public class CommandTeleport : UnturnedCommand
    {
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;
        private readonly IConfiguration m_Configuration;
        private readonly IUnturnedUserDirectory m_UnturnedUserDirectory;

        public CommandTeleport(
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

            switch (Context.Parameters.Count)
            {
                case 1: // /tp <player> or /tp <place>
                    {
                        if (user == null)
                        {
                            await Context.Actor.PrintHintAsync(m_StringLocalizer["CONSOLE_CANNOT_EXECUTE"]);
                            return;
                        }
                        await CheckPermissionAsync("uessentials.teleport");
                        string arg = Context.Parameters[0];
                        UnturnedUser? targetPlayer = m_UnturnedUserDirectory.FindUser(arg, UserSearchMode.FindByNameOrId) as UnturnedUser;

                        if (targetPlayer != null)
                        {
                            await UniTask.SwitchToMainThread();
                            CommandBack.SetPreviousPosition(user.SteamId.m_SteamID, user.Player.Player.transform.position);
                            user.Player.Player.teleportToLocationUnsafe(targetPlayer.Player.Player.transform.position, targetPlayer.Player.Player.transform.rotation.eulerAngles.y);
                            await user.PrintHintAsync(m_StringLocalizer["TELEPORTED_TO_PLAYER", targetPlayer.DisplayName]);
                        }
                        else
                        {
                            var location = FindLocation(arg, out string locationName);
                            if (location != null)
                            {
                                await UniTask.SwitchToMainThread();
                                CommandBack.SetPreviousPosition(user.SteamId.m_SteamID, user.Player.Player.transform.position);
                                user.Player.Player.teleportToLocationUnsafe(location.Value + Vector3.up * 2f, 0f);
                                await user.PrintHintAsync(m_StringLocalizer["TELEPORTED_TO_LOCATION", locationName]);
                            }
                            else
                            {
                                await user.PrintHintAsync(m_StringLocalizer["PLAYER_NOT_FOUND", arg]);
                            }
                        }
                        break;
                    }
                case 2: // /tp <targetPlayer> <destinationPlayer> or /tp <targetPlayer> <location>
                    {
                        await CheckPermissionAsync("uessentials.teleport.other");

                        string targetPlayerName = Context.Parameters[0];
                        UnturnedUser? targetPlayer = m_UnturnedUserDirectory.FindUser(targetPlayerName, UserSearchMode.FindByNameOrId) as UnturnedUser;

                        if (targetPlayer == null)
                        {
                            await Context.Actor.PrintHintAsync(m_StringLocalizer["PLAYER_NOT_FOUND", targetPlayerName]);
                            return;
                        }

                        string destinationArg = Context.Parameters[1];
                        UnturnedUser? destinationPlayer = m_UnturnedUserDirectory.FindUser(destinationArg, UserSearchMode.FindByNameOrId) as UnturnedUser;

                        if (destinationPlayer != null)
                        {
                            await UniTask.SwitchToMainThread();
                            CommandBack.SetPreviousPosition(targetPlayer.SteamId.m_SteamID, targetPlayer.Player.Player.transform.position);
                            targetPlayer.Player.Player.teleportToLocationUnsafe(destinationPlayer.Player.Player.transform.position, destinationPlayer.Player.Player.transform.rotation.eulerAngles.y);
                            await Context.Actor.PrintHintAsync(m_StringLocalizer["TELEPORTED_OTHER_TO_PLAYER", targetPlayer.DisplayName, destinationPlayer.DisplayName]);
                            await targetPlayer.PrintHintAsync(m_StringLocalizer["TELEPORTED_TO_PLAYER", destinationPlayer.DisplayName]);
                        }
                        else
                        {
                            var location = FindLocation(destinationArg, out string locationName);
                            if (location != null)
                            {
                                await UniTask.SwitchToMainThread();
                                CommandBack.SetPreviousPosition(targetPlayer.SteamId.m_SteamID, targetPlayer.Player.Player.transform.position);
                                targetPlayer.Player.Player.teleportToLocationUnsafe(location.Value + Vector3.up * 2f, 0f);
                                await Context.Actor.PrintHintAsync(m_StringLocalizer["TELEPORTED_OTHER_TO_LOCATION", targetPlayer.DisplayName, locationName]);
                                await targetPlayer.PrintHintAsync(m_StringLocalizer["TELEPORTED_TO_LOCATION", locationName]);
                            }
                            else
                            {
                                await Context.Actor.PrintHintAsync(m_StringLocalizer["PLAYER_NOT_FOUND", destinationArg]);
                            }
                        }
                        break;
                    }
                case 3: // /tp <x> <y> <z>
                    {
                        if (user == null)
                        {
                            await Context.Actor.PrintHintAsync(m_StringLocalizer["CONSOLE_CANNOT_EXECUTE"]);
                            return;
                        }
                        await CheckPermissionAsync("uessentials.teleport");

                        if (float.TryParse(Context.Parameters[0], out float x) &&
                            float.TryParse(Context.Parameters[1], out float y) &&
                            float.TryParse(Context.Parameters[2], out float z))
                        {
                            await UniTask.SwitchToMainThread();
                            CommandBack.SetPreviousPosition(user.SteamId.m_SteamID, user.Player.Player.transform.position);
                            user.Player.Player.teleportToLocationUnsafe(new Vector3(x, y, z), 0f);
                            await user.PrintHintAsync(m_StringLocalizer["TELEPORTED_TO_COORDS", x, y, z]);
                        }
                        else
                        {
                            await user.PrintHintAsync(m_StringLocalizer["INVALID_COORDS", Context.Parameters[0], Context.Parameters[1], Context.Parameters[2]]);
                        }
                        break;
                    }
                case 4: // /tp <targetPlayer> <x> <y> <z>
                    {
                        await CheckPermissionAsync("uessentials.teleport.other");

                        string targetPlayerName = Context.Parameters[0];
                        UnturnedUser? targetPlayer = m_UnturnedUserDirectory.FindUser(targetPlayerName, UserSearchMode.FindByNameOrId) as UnturnedUser;

                        if (targetPlayer == null)
                        {
                            await Context.Actor.PrintHintAsync(m_StringLocalizer["PLAYER_NOT_FOUND", targetPlayerName]);
                            return;
                        }

                        if (!float.TryParse(Context.Parameters[1], out float x) ||
                            !float.TryParse(Context.Parameters[2], out float y) ||
                            !float.TryParse(Context.Parameters[3], out float z))
                        {
                            await Context.Actor.PrintHintAsync(m_StringLocalizer["INVALID_COORDS", Context.Parameters[1], Context.Parameters[2], Context.Parameters[3]]);
                            return;
                        }

                        await UniTask.SwitchToMainThread();
                        Vector3 position = new Vector3(x, y, z);
                        targetPlayer.Player.Player.teleportToLocationUnsafe(position, targetPlayer.Player.Player.transform.rotation.eulerAngles.y);
                        await Context.Actor.PrintHintAsync(m_StringLocalizer["TELEPORTED_OTHER_TO_COORDS", targetPlayer.DisplayName, x, y, z]);
                        await targetPlayer.PrintHintAsync(m_StringLocalizer["TELEPORTED_TO_COORDS", x, y, z]);
                        break;
                    }
                default:
                    throw new CommandWrongUsageException(Context);
            }
        }

        private Vector3? FindLocation(string name, out string locationName)
        {
            locationName = name;

            // Search for location nodes (cities, towns) - PRIORITIZED
            if (LevelNodes.nodes != null)
            {
                var node = LevelNodes.nodes.OfType<LocationNode>()
                    .FirstOrDefault(n => n.name.Contains(name, StringComparison.OrdinalIgnoreCase));
                
                if (node != null)
                {
                    locationName = node.name;
                    return node.point;
                }
            }

            // Only search for objects if no city/town was found
            if (LevelObjects.objects != null)
            {
                foreach (var region in LevelObjects.objects)
                {
                    if (region == null) continue;
                    foreach (var obj in region)
                    {
                        if (obj == null || obj.asset == null) continue;
                        
                        // Check object name or asset name
                        if (obj.asset.objectName != null && obj.asset.objectName.Equals(name, StringComparison.OrdinalIgnoreCase))
                        {
                            locationName = obj.asset.objectName;
                            return obj.transform.position;
                        }
                        
                        if (obj.asset.name != null && obj.asset.name.Equals(name, StringComparison.OrdinalIgnoreCase))
                        {
                            locationName = obj.asset.name;
                            return obj.transform.position;
                        }
                    }
                }
            }

            return null;
        }
    }
}

