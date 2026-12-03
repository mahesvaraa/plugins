using UEssentialsOpenMod.Extensions;
using System;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Localization;
using OpenMod.API.Commands;
using OpenMod.Core.Commands;
using OpenMod.Core.Permissions;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Players;
using OpenMod.Unturned.Users;
using UEssentialsOpenMod.Services;

namespace UEssentialsOpenMod.Commands
{
    [Command("arrest")]
    [CommandDescription("Arrests a player.")]
    [CommandSyntax("<player>")]
    [RegisterCommandPermission("uessentials.arrest")]
    public class CommandArrest : UnturnedCommand
    {
        private readonly IArrestService m_ArrestService;
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;

        public CommandArrest(
            IArrestService arrestService,
            IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_ArrestService = arrestService;
            m_StringLocalizer = stringLocalizer;
        }

        protected override async UniTask OnExecuteAsync()
        {
            if (Context.Parameters.Count != 1)
            {
                throw new CommandWrongUsageException(Context);
            }

            var arrester = (Context.Actor as UnturnedUser)?.Player ?? (Context.Actor as UnturnedPlayer);
            if (arrester == null)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["common:player_only"]);
                return;
            }

            if (!Context.Parameters.TryGet<UnturnedPlayer>(0, out var victim) || victim == null)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["PLAYER_NOT_FOUND", Context.Parameters[0]]);
                return;
            }

            if (victim.SteamId == arrester.SteamId)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["ARREST_CANNOT_ARREST_SELF"]);
                return;
            }

            if (m_ArrestService.IsArrested(victim.SteamId.ToString()))
            {
                m_ArrestService.Release(victim);
                await Context.Actor.PrintHintAsync(m_StringLocalizer["ARREST_RELEASED", victim.SteamPlayer.playerID.characterName]);
                await victim.PrintHintAsync(m_StringLocalizer["ARREST_VICTIM_RELEASED", arrester.SteamPlayer.playerID.characterName], System.Drawing.Color.White);
            }
            else
            {
                m_ArrestService.Arrest(arrester, victim);
                await Context.Actor.PrintHintAsync(m_StringLocalizer["ARREST_ARRESTED", victim.SteamPlayer.playerID.characterName]);
                await victim.PrintHintAsync(m_StringLocalizer["ARREST_VICTIM_ARRESTED", arrester.SteamPlayer.playerID.characterName], System.Drawing.Color.White);
            }
        }
    }
}
