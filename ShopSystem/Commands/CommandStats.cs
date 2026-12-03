using System;
using System.Threading.Tasks;
using Microsoft.Extensions.Localization;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using ShopSystem.Services;
using Cysharp.Threading.Tasks;
using OpenMod.API.Users;
using OpenMod.Core.Users;

namespace ShopSystem.Commands
{
    [Command("stats")]
    [CommandDescription("Check your or another player's stats")]
    [CommandSyntax("[player]")]
    public class CommandStats : UnturnedCommand
    {
        private readonly IPlayerService m_PlayerService;
        private readonly IUserManager m_UserManager;
        private readonly IStringLocalizer m_StringLocalizer;

        public CommandStats(
            IPlayerService playerService,
            IUserManager userManager,
            IStringLocalizer stringLocalizer,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_PlayerService = playerService;
            m_UserManager = userManager;
            m_StringLocalizer = stringLocalizer;
        }

        protected override async UniTask OnExecuteAsync()
        {
            IUser? foundUser;

            if (Context.Parameters.Count == 0)
            {
                if (Context.Actor is not UnturnedUser user)
                {
                    await Context.Actor.PrintMessageAsync(m_StringLocalizer["common:player_only"]);
                    return;
                }
                foundUser = user;
            }
            else
            {
                var targetName = Context.Parameters[0];
                foundUser = await m_UserManager.FindUserAsync(KnownActorTypes.Player, targetName, UserSearchMode.FindByName);
            }

            if (foundUser is not UnturnedUser targetUnturnedUser)
            {
                await Context.Actor.PrintMessageAsync(m_StringLocalizer["common:not_found", Context.Parameters[0]]);
                return;
            }

            var dbPlayer = await m_PlayerService.GetOrCreatePlayerAsync(targetUnturnedUser.SteamId.ToString(), targetUnturnedUser.DisplayName);
            
            double kdr = dbPlayer.Deaths == 0 ? dbPlayer.Kills : Math.Round((double)dbPlayer.Kills / dbPlayer.Deaths, 2);

            await Context.Actor.PrintMessageAsync(m_StringLocalizer["stats:stats_header", targetUnturnedUser.DisplayName]);
            await Context.Actor.PrintMessageAsync(m_StringLocalizer["stats:kills", dbPlayer.Kills]);
            await Context.Actor.PrintMessageAsync(m_StringLocalizer["stats:deaths", dbPlayer.Deaths]);
            await Context.Actor.PrintMessageAsync(m_StringLocalizer["stats:kdr", kdr]);
            await Context.Actor.PrintMessageAsync(m_StringLocalizer["stats:zombie_kills", dbPlayer.ZombieKills]);
            await Context.Actor.PrintMessageAsync(m_StringLocalizer["stats:points", dbPlayer.Points]);
            await Context.Actor.PrintMessageAsync(m_StringLocalizer["stats:playtime", dbPlayer.Playtime]);
        }
    }
}
