using UEssentialsOpenMod.Extensions;
using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Localization;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Players;
using OpenMod.Unturned.Users;
using SDG.Unturned;
using UEssentialsOpenMod.Services;

using Cysharp.Threading.Tasks;

namespace UEssentialsOpenMod.Commands
{
    [Command("baselog")]
    [CommandDescription("Shows damage history for nearby structures")]
    public class CommandBaseLog : UnturnedCommand
    {
        private readonly IBaseLogService m_BaseLogService;
        private readonly UEssentialsConfiguration m_Configuration;
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;

        public CommandBaseLog(
            IBaseLogService baseLogService,
            IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_BaseLogService = baseLogService;
            m_StringLocalizer = stringLocalizer;
            m_Configuration = (UEssentialsConfiguration)serviceProvider.GetService(typeof(UEssentialsConfiguration))!;
        }

        protected override async UniTask OnExecuteAsync()
        {
            var unturnedPlayer = (Context.Actor as UnturnedUser)?.Player ?? (Context.Actor as UnturnedPlayer);
            if (unturnedPlayer == null)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["common:player_only"]);
                return;
            }
            
            await UniTask.SwitchToMainThread();
            var pos = unturnedPlayer.Player.transform.position;
            await UniTask.SwitchToThreadPool();

            var radius = 10f; // Check logs within 10m
            var logs = m_BaseLogService.GetLogsNear(pos, radius);

            if (logs.Count == 0)
            {
                await unturnedPlayer.PrintHintAsync(m_StringLocalizer["baselog:not_found"]);
                return;
            }

            await unturnedPlayer.PrintHintAsync(m_StringLocalizer["baselog:header", new { Count = logs.Count }]);
            foreach (var log in logs.Take(10)) // Show top 10
            {
                var timestamp = log.Timestamp.ToString("HH:mm:ss");
                await unturnedPlayer.PrintHintAsync(m_StringLocalizer["baselog:entry", new { Timestamp = timestamp, PlayerName = log.PlayerName, Action = log.Action }]);
            }
        }
    }
}
