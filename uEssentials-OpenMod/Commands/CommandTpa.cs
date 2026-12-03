#nullable enable
using UEssentialsOpenMod.Extensions;
using OpenMod.Unturned.Commands;
using OpenMod.Core.Commands;
using Cysharp.Threading.Tasks;
using OpenMod.Unturned.Users;
using OpenMod.Unturned.Players;
using OpenMod.Unturned.Events;
using OpenMod.API.Users;
using SDG.Unturned;
using Steamworks;
using OpenMod.UnityEngine.Extensions;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using UnityEngine;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Localization;
using OpenMod.API.Commands;
using OpenMod.Core.Permissions;
using UEssentialsOpenMod.Configuration;

namespace UEssentialsOpenMod.Commands
{
    [Command("tpa")]
    [CommandDescription("Teleport request to another player.")]
    [CommandSyntax("<player | accept | deny | cancel>")]
    [RegisterCommandPermission("uessentials.tpa")]
    [RegisterCommandPermission("uessentials.tpa.accept")]
    [RegisterCommandPermission("uessentials.tpa.deny")]
    [RegisterCommandPermission("uessentials.tpa.cancel")]
    public class CommandTpa : UnturnedCommand
    {
        private static readonly ConcurrentDictionary<ulong, ulong> s_Requests = new();
        private readonly IUnturnedUserDirectory m_UnturnedUserDirectory;
        private readonly IConfiguration m_Configuration;
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;
        private const int ExpireDelaySeconds = 60;

        public CommandTpa(
            IUnturnedUserDirectory unturnedUserDirectory, 
            IConfiguration configuration, 
            IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_UnturnedUserDirectory = unturnedUserDirectory;
            m_Configuration = configuration;
            m_StringLocalizer = stringLocalizer;
        }

        protected override async UniTask OnExecuteAsync()
        {
            if (Context.Actor is not UnturnedUser user)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["CONSOLE_CANNOT_EXECUTE"]);
                return;
            }

            var args = Context.Parameters;
            var senderId = user.SteamId.m_SteamID;

            if (args.Count == 0)
            {
                throw new CommandWrongUsageException(Context);
            }

            var subCmd = args[0].ToLower();
            var config = m_Configuration.Get<UEssentialsConfiguration>();
            int delaySeconds = config?.Tpa.TeleportDelay ?? 5;
            bool cancelOnMove = config?.Tpa.CancelTeleportWhenMove ?? true;

            switch (subCmd)
            {
                case "accept":
                case "a":
                    {
                        await CheckPermissionAsync("uessentials.tpa.accept");
                        if (!s_Requests.Values.Contains(senderId))
                        {
                            await Context.Actor.PrintHintAsync(m_StringLocalizer["TPA_NONE"]);
                            return;
                        }
                        var whoSentId = s_Requests.FirstOrDefault(x => x.Value == senderId).Key;
                        var whoSent = m_UnturnedUserDirectory.FindUser(new CSteamID(whoSentId)) as UnturnedUser;
                        if (whoSent == null)
                        {
                            await Context.Actor.PrintHintAsync(m_StringLocalizer["PLAYER_NOT_FOUND", "Unknown"]);
                            return;
                        }
                        await Context.Actor.PrintHintAsync(m_StringLocalizer["TPA_ACCEPTED_SENDER", whoSent.DisplayName]);
                        await whoSent.PrintHintAsync(m_StringLocalizer["TPA_ACCEPTED", user.DisplayName]);
                        s_Requests.TryRemove(whoSentId, out _);

                        await UniTask.SwitchToMainThread();
                        var startPosition = whoSent.Player.Transform.Position;

                        if (delaySeconds > 0)
                        {
                            await whoSent.PrintHintAsync(m_StringLocalizer["TELEPORT_DELAY", delaySeconds]);
                            var delayMs = delaySeconds * 1000;
                            var intervalMs = 250;
                            var elapsedMs = 0;

                            while (elapsedMs < delayMs)
                            {
                                await UniTask.Delay(intervalMs);
                                elapsedMs += intervalMs;

                                if (cancelOnMove && UnityEngine.Vector3.Distance(startPosition.ToUnityVector(), whoSent.Player.Transform.Position.ToUnityVector()) > 0.5f)
                                {
                                    await whoSent.PrintHintAsync(m_StringLocalizer["TELEPORT_CANCELLED_MOVED"]);
                                    await Context.Actor.PrintHintAsync(m_StringLocalizer["TPA_CANCELLED_MOVE_TARGET", whoSent.DisplayName]);
                                    return;
                                }
                            }
                        }

                        whoSent.Player.Player.teleportToLocationUnsafe(user.Player.Player.transform.position + new UnityEngine.Vector3(0f, 0.5f, 0f), 0);
                        CommandBack.SetPreviousPosition(whoSent.SteamId.m_SteamID, startPosition.ToUnityVector());
                        await whoSent.PrintHintAsync(m_StringLocalizer["TPA_SUCCESS"]);
                        break;
                    }
                case "deny":
                case "d":
                    {
                        await CheckPermissionAsync("uessentials.tpa.deny");
                        if (!s_Requests.Values.Contains(senderId))
                        {
                            await Context.Actor.PrintHintAsync(m_StringLocalizer["TPA_NONE"]);
                            return;
                        }
                        var whoSentId = s_Requests.FirstOrDefault(x => x.Value == senderId).Key;
                        var whoSent = m_UnturnedUserDirectory.FindUser(new CSteamID(whoSentId));
                        if (whoSent != null)
                        {
                            await whoSent.PrintHintAsync(m_StringLocalizer["TPA_DENIED", user.DisplayName]);
                        }
                        await Context.Actor.PrintHintAsync(m_StringLocalizer["TPA_DENIED_SENDER", whoSent?.DisplayName ?? "Unknown"]);
                        s_Requests.TryRemove(whoSentId, out _);
                        break;
                    }
                case "cancel":
                case "c":
                    {
                        await CheckPermissionAsync("uessentials.tpa.cancel");
                        if (!s_Requests.ContainsKey(senderId))
                        {
                            await Context.Actor.PrintHintAsync(m_StringLocalizer["TPA_NONE"]);
                            return;
                        }
                        s_Requests.TryRemove(senderId, out _);
                        await Context.Actor.PrintHintAsync(m_StringLocalizer["TPA_CANCELLED"]);
                        break;
                    }
                default:
                    {
                        await CheckPermissionAsync("uessentials.tpa");
                        var targetName = args[0];
                        var target = m_UnturnedUserDirectory.FindUser(targetName, UserSearchMode.FindByNameOrId) as UnturnedUser;
                        if (target == null)
                        {
                            await Context.Actor.PrintHintAsync(m_StringLocalizer["PLAYER_NOT_FOUND", targetName]);
                            return;
                        }
                        if (target.SteamId.m_SteamID == user.SteamId.m_SteamID)
                        {
                            await Context.Actor.PrintHintAsync(m_StringLocalizer["TPA_YOURSELF"]);
                            return;
                        }
                        if (s_Requests.TryGetValue(senderId, out var existingTargetId))
                        {
                            if (existingTargetId == target.SteamId.m_SteamID)
                            {
                                await Context.Actor.PrintHintAsync(m_StringLocalizer["TPA_ALREADY_SENT", target.DisplayName]);
                                return;
                            }
                            s_Requests.TryRemove(senderId, out _);
                        }
                        s_Requests.TryAdd(senderId, target.SteamId.m_SteamID);
                        await Context.Actor.PrintHintAsync(m_StringLocalizer["TPA_SENT_SENDER", target.DisplayName]);
                        await target.PrintHintAsync(m_StringLocalizer["TPA_RECEIVED", user.DisplayName]);
                        
                        var capturedSenderId = senderId;
                        var capturedTargetId = target.SteamId.m_SteamID;
                        var capturedTargetName = target.DisplayName;
                        
                        UniTask.RunOnThreadPool(async () =>
                        {
                            await UniTask.Delay(TimeSpan.FromSeconds(ExpireDelaySeconds));
                            if (s_Requests.TryGetValue(capturedSenderId, out var currentTargetId) && currentTargetId == capturedTargetId)
                            {
                                s_Requests.TryRemove(capturedSenderId, out _);
                                var originalSender = m_UnturnedUserDirectory.FindUser(new CSteamID(capturedSenderId)) as UnturnedUser;
                                if (originalSender != null)
                                {
                                    await originalSender.PrintHintAsync(m_StringLocalizer["TPA_EXPIRED", capturedTargetName]);
                                }
                            }
                        }).Forget();
                        break;
                    }
            }
        }
    }
}


