using UEssentialsOpenMod.Extensions;
using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Localization;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Players;
using OpenMod.Unturned.Users;
using OpenMod.API.Users;
using UEssentialsOpenMod.Services;

using Cysharp.Threading.Tasks;

namespace UEssentialsOpenMod.Commands
{
    [Command("audit")]
    [CommandDescription("Shows command history for a player")]
    [CommandSyntax("<player>")]
    public class CommandAudit : UnturnedCommand
    {
        private readonly IAuditService m_AuditService;
        private readonly IUnturnedUserDirectory m_UnturnedUserDirectory;
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;

        public CommandAudit(
            IAuditService auditService,
            IUnturnedUserDirectory unturnedUserDirectory,
            IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_AuditService = auditService;
            m_UnturnedUserDirectory = unturnedUserDirectory;
            m_StringLocalizer = stringLocalizer;
        }

        protected override async UniTask OnExecuteAsync()
        {
            var unturnedPlayer = (Context.Actor as UnturnedUser)?.Player ?? (Context.Actor as UnturnedPlayer);
            string targetName;
            if (Context.Parameters.Count == 0)
            {
                if (unturnedPlayer == null)
                {
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["common:player_only"]);
                    return;
                }
                targetName = unturnedPlayer.SteamId.ToString();
            }
            else
            {
                targetName = Context.Parameters[0];
            }
            var targetUser = m_UnturnedUserDirectory.FindUser(targetName, UserSearchMode.FindByNameOrId);

            if (targetUser == null || targetUser.Player == null)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["audit:player_not_found", new { Name = targetName }]);
                return;
            }

            var target = targetUser.Player;
            var history = m_AuditService.GetHistory(target.SteamId.ToString());

            if (history.Count == 0)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["audit:no_history", new { Name = target.SteamPlayer.playerID.characterName }]);
                return;
            }

            await Context.Actor.PrintHintAsync(m_StringLocalizer["audit:header", new { Name = target.SteamPlayer.playerID.characterName }]);
            foreach (var entry in history.Take(15)) // Show last 15 actions
            {
                await Context.Actor.PrintHintAsync($"[{entry.Timestamp:HH:mm:ss}] {entry.Action}");
            }
        }
    }
}
