using System;
using System.Threading.Tasks;
using Microsoft.Extensions.Localization;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using ShopSystem.Services;
using Cysharp.Threading.Tasks;
using OpenMod.Core.Users;
using OpenMod.API.Users;

namespace ShopSystem.Commands
{
    [Command("rank")]
    [CommandDescription("Check your current rank and points")]
    [CommandSyntax("[player]")]
    public class CommandRank : UnturnedCommand
    {
        private readonly IPlayerService m_PlayerService;
        private readonly IRankService m_RankService;
        private readonly IStringLocalizer m_StringLocalizer;
        private readonly IUserManager m_UserManager;

        public CommandRank(
            IPlayerService playerService,
            IRankService rankService,
            IStringLocalizer stringLocalizer,
            IUserManager userManager,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_PlayerService = playerService;
            m_RankService = rankService;
            m_StringLocalizer = stringLocalizer;
            m_UserManager = userManager;
        }

        protected override async UniTask OnExecuteAsync()
        {
            UnturnedUser targetUser;
            if (Context.Parameters.Count > 0)
            {
                var search = Context.Parameters[0];
                var foundUser = await m_UserManager.FindUserAsync(KnownActorTypes.Player, search, UserSearchMode.FindByName);
                if (foundUser is not UnturnedUser unturnedUser)
                {
                    await Context.Actor.PrintMessageAsync(m_StringLocalizer["common:not_found", search]);
                    return;
                }
                targetUser = unturnedUser;
            }
            else
            {
                if (Context.Actor is not UnturnedUser user)
                {
                    await Context.Actor.PrintMessageAsync(m_StringLocalizer["common:player_only"]);
                    return;
                }
                targetUser = user;
            }

            var dbPlayer = await m_PlayerService.GetOrCreatePlayerAsync(targetUser.SteamId.ToString(), targetUser.DisplayName);
            var rankName = m_RankService.GetRankName(dbPlayer.Points);
            var nextRankName = m_RankService.GetNextRankName(dbPlayer.Points);
            var pointsToNext = m_RankService.GetPointsToNextRank(dbPlayer.Points);

            await Context.Actor.PrintMessageAsync(m_StringLocalizer["ranks:current_rank", targetUser.DisplayName, rankName, dbPlayer.Points]);
            
            if (nextRankName != null)
            {
                await Context.Actor.PrintMessageAsync(m_StringLocalizer["ranks:next_rank", nextRankName, pointsToNext]);
            }
            else
            {
                await Context.Actor.PrintMessageAsync(m_StringLocalizer["ranks:max_rank"]);
            }
        }
    }
}
