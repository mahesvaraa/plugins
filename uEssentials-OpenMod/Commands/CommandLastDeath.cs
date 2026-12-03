using UEssentialsOpenMod.Extensions;
using System;
using System.Threading.Tasks;
using Microsoft.Extensions.Localization;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Players;
using OpenMod.Unturned.Users;
using SDG.Unturned;
using UEssentialsOpenMod.Services;
using UnityEngine;

using Cysharp.Threading.Tasks;

namespace UEssentialsOpenMod.Commands
{
    [Command("lastdeath")]
    [CommandDescription("Shows your last death position on map")]
    public class CommandLastDeath : UnturnedCommand
    {
        private readonly IDeathService m_DeathService;
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;

        public CommandLastDeath(
            IDeathService deathService,
            IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_DeathService = deathService;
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
            var deathPos = m_DeathService.GetLastDeath(unturnedPlayer.SteamId.ToString());

            if (deathPos == null)
            {
                await unturnedPlayer.PrintHintAsync(m_StringLocalizer["lastdeath:not_found"]);
                return;
            }

            await UniTask.SwitchToMainThread();
            // Set marker
            unturnedPlayer.Player.quests.replicateSetMarker(true, deathPos.Value, m_StringLocalizer["lastdeath:marker_name"]);
            await UniTask.SwitchToThreadPool();
            
            await unturnedPlayer.PrintHintAsync(m_StringLocalizer["lastdeath:success"]);
        }
    }
}
