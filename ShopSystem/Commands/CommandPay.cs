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
    [Command("pay")]
    [CommandDescription("Transfer money to another player")]
    [CommandSyntax("<player> <amount>")]
    public class CommandPay : UnturnedCommand
    {
        private readonly IEconomyService m_EconomyService;
        private readonly IUserManager m_UserManager;
        private readonly IConfiguration m_Configuration;
        private readonly IStringLocalizer m_StringLocalizer;

        public CommandPay(
            IEconomyService economyService,
            IUserManager userManager,
            IConfiguration configuration,
            IStringLocalizer stringLocalizer,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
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
                throw new CommandWrongUsageException(Context);
            }

            var targetPlayerName = Context.Parameters[0];
            if (!decimal.TryParse(Context.Parameters[1], out var amount) || amount <= 0)
            {
                throw new CommandWrongUsageException(Context);
            }

            var targetUser = await m_UserManager.FindUserAsync(KnownActorTypes.Player, targetPlayerName, UserSearchMode.FindByName);
            if (targetUser is not UnturnedUser targetUnturnedUser)
            {
                await user.PrintMessageAsync(m_StringLocalizer["common:not_found", targetPlayerName]);
                return;
            }

            var success = await m_EconomyService.TransferAsync(user.SteamId.ToString(), targetUnturnedUser.SteamId.ToString(), amount);
            var currencySymbol = m_Configuration.GetValue<string>("Economy:CurrencySymbol", "$");

            if (success)
            {
                await user.PrintMessageAsync(m_StringLocalizer["economy:paid", amount, currencySymbol, targetUnturnedUser.DisplayName]);
                await targetUnturnedUser.PrintMessageAsync(m_StringLocalizer["economy:received", amount, currencySymbol, user.DisplayName]);
            }
            else
            {
                var balance = await m_EconomyService.GetBalanceAsync(user.SteamId.ToString());
                await user.PrintMessageAsync(m_StringLocalizer["common:insufficient_funds", amount, balance]);
            }
        }
    }
}
