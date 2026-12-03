#nullable enable
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using UnityEngine;
using Microsoft.Extensions.Configuration;
using OpenMod.API.Commands;
using OpenMod.Core.Commands;
using OpenMod.Core.Permissions;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Players;
using OpenMod.Unturned.Users;
using SDG.Unturned;
using UEssentialsOpenMod.Extensions;
using OpenMod.API.Eventing;
using OpenMod.API.Permissions;
using OpenMod.UnityEngine.Extensions;
using Microsoft.Extensions.Localization;

namespace UEssentialsOpenMod.Commands
{
    [Command("home")]
    [CommandDescription("Teleports you to your bed.")]
    [RegisterCommandPermission("uessentials.home")]
    public class CommandHome : UnturnedCommand
    {
        private readonly IConfiguration m_Configuration;
        private readonly IHomeStorage m_HomeStorage;
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;

        public CommandHome(
            IConfiguration configuration,
            IHomeStorage homeStorage,
            IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_Configuration = configuration;
            m_HomeStorage = homeStorage;
            m_StringLocalizer = stringLocalizer;
        }

        protected override async UniTask OnExecuteAsync()
        {
            var unturnedPlayer = (Context.Actor as UnturnedUser)?.Player ?? (Context.Actor as UnturnedPlayer);
            if (unturnedPlayer == null)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["common:player_only"]);
                return;
            }

            await CheckPermissionAsync("uessentials.home");

            await m_HomeStorage.LoadAsync();
            var homePos = m_HomeStorage.GetHome(unturnedPlayer.SteamId.m_SteamID);
            if (homePos == null)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["HOME_NOT_FOUND"]);
                return;
            }
            if (float.IsNaN(homePos.Value.x) || float.IsNaN(homePos.Value.y) || float.IsNaN(homePos.Value.z))
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["INVALID_COORDS", homePos.Value.x, homePos.Value.y, homePos.Value.z]);
                return;
            }

            await UniTask.SwitchToMainThread();
            var player = unturnedPlayer.Player;

            if (player.stance.stance == SDG.Unturned.EPlayerStance.DRIVING ||
                player.stance.stance == SDG.Unturned.EPlayerStance.SITTING)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["CANNOT_TELEPORT_DRIVING"]);
                return;
            }

            var config = m_Configuration.Get<UEssentialsConfiguration>();
            int delaySeconds = config?.Home.TeleportDelay ?? 5;
            bool cancelOnMove = config?.Home.CancelTeleportWhenMove ?? true;

            if (await Context.Actor.HasPermissionAsync("uessentials.bypass.homecooldown"))
            {
                delaySeconds = 0;
            }

            if (delaySeconds > 0)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["HOME_DELAY", delaySeconds]);
                
                var startPosition = player.transform.position;
                var delayMs = delaySeconds * 1000;
                var intervalMs = 250;
                var elapsedMs = 0;

                while (elapsedMs < delayMs)
                {
                    await UniTask.Delay(intervalMs);
                    elapsedMs += intervalMs;

                    if (cancelOnMove && Vector3.Distance(startPosition, player.transform.position) > 0.5f)
                    {
                        await Context.Actor.PrintHintAsync(m_StringLocalizer["HOME_CANCELLED_MOVE"]);
                        return;
                    }
                }
            }
            
            UEssentialsOpenMod.Commands.CommandBack.SetPreviousPosition(unturnedPlayer.SteamId.m_SteamID, player.transform.position);
            player.teleportToLocationUnsafe(new UnityEngine.Vector3(homePos.Value.x, homePos.Value.y + 0.5f, homePos.Value.z), player.transform.rotation.eulerAngles.y);
            await Context.Actor.PrintHintAsync(m_StringLocalizer["HOME_TELEPORTED"]);
        }
    }
}


