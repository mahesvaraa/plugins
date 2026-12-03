#nullable enable
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Localization;
using OpenMod.API.Commands;
using OpenMod.API.Eventing;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using OpenMod.UnityEngine.Extensions;
using UEssentialsOpenMod.Extensions;
using UEssentialsOpenMod.Commands;
using SDG.Unturned;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using UEssentialsOpenMod.Modules.Warp.Configuration;
using UEssentialsOpenMod.Modules.Warp.Services;
using OpenMod.Core.Permissions;
using UnityEngine;

namespace UEssentialsOpenMod.Modules.Warp.Commands
{
    [Command("warp")]
    [CommandAlias("w")]
    [CommandDescription("Teleport you to given warp.")]
    [RegisterCommandPermission("uessentials.warp")]
    [RegisterCommandPermission("uessentials.warp.bypasscooldown")]
    public class CommandWarp : UnturnedCommand
    {
        private readonly IWarpManager m_WarpManager;
        private readonly IConfiguration m_Configuration;
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;
        private readonly IEventBus m_EventBus;

        private static readonly ConcurrentDictionary<string, UniTask> s_PlayerCooldowns = new ConcurrentDictionary<string, UniTask>();

        public CommandWarp(
            IWarpManager warpManager,
            IConfiguration configuration,
            IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer,
            IEventBus eventBus,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_WarpManager = warpManager;
            m_Configuration = configuration;
            m_StringLocalizer = stringLocalizer;
            m_EventBus = eventBus;
        }

        protected override async UniTask OnExecuteAsync()
        {
            if (Context.Parameters.Count != 1)
            {
                throw new CommandWrongUsageException(Context);
            }

            if (Context.Actor is not UnturnedUser user)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["CONSOLE_CANNOT_EXECUTE"]);
                return;
            }

            await CheckPermissionAsync("uessentials.warp");

            var warpName = Context.Parameters[0];

            if (!m_WarpManager.Contains(warpName))
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["WARP_NOT_FOUND", warpName]);
                return;
            }

            var warp = m_WarpManager.GetByName(warpName);
            if (warp == null)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["WARP_NOT_FOUND", warpName]);
                return;
            }

            var tcs = new UniTaskCompletionSource();
            if (!s_PlayerCooldowns.TryAdd(user.Id, tcs.Task))
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["ALREADY_WAITING"]);
                return;
            }

            var config = m_Configuration.Get<WarpConfiguration>();
            var teleportDelay = config?.TeleportDelay ?? 0;
            var bypassCooldown = await user.HasPermissionAsync("uessentials.warp.bypasscooldown");

            if (teleportDelay > 0 && !bypassCooldown)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["WARP_COOLDOWN", teleportDelay]);
                
                try
                {
                    await UniTask.Delay(TimeSpan.FromSeconds(teleportDelay));
                }
                catch (OperationCanceledException)
                {
                    return;
                }
                finally
                {
                    s_PlayerCooldowns.TryRemove(user.Id, out _);
                }
            }
            else
            {
                s_PlayerCooldowns.TryRemove(user.Id, out _);
            }

            await UniTask.SwitchToMainThread();

            var player = user.Player;

            if (player.Player.life.isDead)
            {
                 await Context.Actor.PrintHintAsync(m_StringLocalizer["WARP_DEAD"]);
                 return;
            }

            if (player.Player.stance.stance == EPlayerStance.DRIVING ||
                player.Player.stance.stance == EPlayerStance.SITTING)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["CANNOT_TELEPORT_DRIVING"]);
                return;
            }

            // Save previous position for /back
            CommandBack.SetPreviousPosition(user.SteamId.m_SteamID, user.Player.Transform.Position.ToUnityVector());

            player.Player.teleportToLocationUnsafe(warp.Location.ToUnityVector(), warp.Rotation);
            await Context.Actor.PrintHintAsync(m_StringLocalizer["WARP_TELEPORTED", warpName]);
        }
    }
}



