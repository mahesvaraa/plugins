using System;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Localization;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using ShopSystem.Services;
using Cysharp.Threading.Tasks;

namespace ShopSystem.Commands
{
    [Command("balance")]
    [CommandAlias("money")]
    [CommandDescription("Check your balance")]
    public class CommandBalance : UnturnedCommand
    {
        private readonly IEconomyService m_EconomyService;
        private readonly IConfiguration m_Configuration;
        private readonly IStringLocalizer m_StringLocalizer;

        public CommandBalance(
            IEconomyService economyService,
            IConfiguration configuration,
            IStringLocalizer stringLocalizer,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_EconomyService = economyService;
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

            var balance = await m_EconomyService.GetBalanceAsync(user.SteamId.ToString());
            var currencySymbol = m_Configuration.GetValue<string>("Economy:CurrencySymbol", "$");

            await user.PrintMessageAsync(m_StringLocalizer["economy:balance", balance, currencySymbol]);
        }
    }
}
