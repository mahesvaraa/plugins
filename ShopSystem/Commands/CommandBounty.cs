using System;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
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
    [Command("bounty")]
    [CommandDescription("Set a bounty on a player")]
    [CommandSyntax("<player> <amount>")]
    public class CommandBounty : UnturnedCommand
    {
        private readonly IPlayerService m_PlayerService;
        private readonly IEconomyService m_EconomyService;
        private readonly IUserManager m_UserManager;
        private readonly IConfiguration m_Configuration;
        private readonly IStringLocalizer m_StringLocalizer;

        public CommandBounty(
            IPlayerService playerService,
            IEconomyService economyService,
            IUserManager userManager,
            IConfiguration configuration,
            IStringLocalizer stringLocalizer,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_PlayerService = playerService;
            m_EconomyService = economyService;
            m_UserManager = userManager;
            m_Configuration = configuration;
            m_StringLocalizer = stringLocalizer;
        }

        protected override async UniTask OnExecuteAsync()
        {
            if (Context.Actor is not UnturnedUser user)
            {
                await Context.Actor.PrintMessageAsync(m_StringLocalizer["common:player_only"]);
                return;
            }

            if (Context.Parameters.Count < 2)
            {
                var dbUser = await m_PlayerService.GetOrCreatePlayerAsync(user.SteamId.ToString(), user.DisplayName);
                var currency = m_Configuration.GetValue<string>("Economy:CurrencySymbol", "$");
                await user.PrintMessageAsync(m_StringLocalizer["hitman:current_bounty", dbUser.Bounty, currency]);
                return;
            }

            var targetName = Context.Parameters[0];
            if (!decimal.TryParse(Context.Parameters[1], out var amount) || amount <= 0)
            {
                throw new CommandWrongUsageException(Context);
            }

            var targetUser = await m_UserManager.FindUserAsync(KnownActorTypes.Player, targetName, UserSearchMode.FindByName);
            if (targetUser is not UnturnedUser targetUnturnedUser)
            {
                await user.PrintMessageAsync(m_StringLocalizer["common:not_found", targetName]);
                return;
            }

            if (targetUnturnedUser.SteamId == user.SteamId)
            {
                await user.PrintMessageAsync("You cannot set a bounty on yourself.");
                return;
            }

            var success = await m_EconomyService.UpdateBalanceAsync(user.SteamId.ToString(), -amount);
            if (success)
            {
                var dbTarget = await m_PlayerService.GetOrCreatePlayerAsync(targetUnturnedUser.SteamId.ToString(), targetUnturnedUser.DisplayName);
                dbTarget.Bounty += amount;
                await m_PlayerService.UpdatePlayerAsync(dbTarget);

                var currencySymbol = m_Configuration.GetValue<string>("Economy:CurrencySymbol", "$");
                await user.PrintMessageAsync(m_StringLocalizer["hitman:bounty_set", targetUnturnedUser.DisplayName, amount, currencySymbol]);
            }
            else
            {
                var balance = await m_EconomyService.GetBalanceAsync(user.SteamId.ToString());
                await user.PrintMessageAsync(m_StringLocalizer["common:insufficient_funds", amount, balance]);
            }
        }
    }
}
