using System;
using System.Linq;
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
    [Command("payadmin")]
    [CommandDescription("Give or take money from a player")]
    [CommandSyntax("<player> <amount>")]
    [CommandActor(typeof(IUser))]
    public class CommandPayAdmin : UnturnedCommand
    {
        private readonly IEconomyService m_EconomyService;
        private readonly IConfiguration m_Configuration;
        private readonly IStringLocalizer m_StringLocalizer;
        private readonly IUnturnedUserDirectory m_UnturnedUserDirectory;

        public CommandPayAdmin(
            IEconomyService economyService,
            IConfiguration configuration,
            IStringLocalizer stringLocalizer,
            IUnturnedUserDirectory unturnedUserDirectory,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_EconomyService = economyService;
            m_Configuration = configuration;
            m_StringLocalizer = stringLocalizer;
            m_UnturnedUserDirectory = unturnedUserDirectory;
        }

        protected override async UniTask OnExecuteAsync()
        {
            if (Context.Parameters.Count < 2)
            {
                throw new CommandWrongUsageException(Context);
            }

            var targetPlayerName = Context.Parameters[0];
            if (!decimal.TryParse(Context.Parameters[1], out var amount))
            {
                throw new CommandWrongUsageException(Context);
            }

            IUser? targetUser = null;

            // 1. Try to find by exact name or ID using directory
            targetUser = m_UnturnedUserDirectory.FindUser(targetPlayerName, UserSearchMode.FindByNameOrId);

            // 2. If not found and it's a numeric string, try to find by partial ID
            if (targetUser == null)
            {
                targetUser = m_UnturnedUserDirectory.GetOnlineUsers()
                    .FirstOrDefault(u => u.Id.EndsWith(targetPlayerName, StringComparison.OrdinalIgnoreCase) || 
                                         u.DisplayName.Contains(targetPlayerName, StringComparison.OrdinalIgnoreCase));
            }

            // 3. Special case for "me"
            if (targetUser == null && (targetPlayerName.Equals("me", StringComparison.OrdinalIgnoreCase) || targetPlayerName.Equals("self", StringComparison.OrdinalIgnoreCase)))
            {
                targetUser = Context.Actor as IUser;
            }

            if (targetUser == null)
            {
                await Context.Actor.PrintMessageAsync(m_StringLocalizer["common:not_found", targetPlayerName]);
                return;
            }

            var success = await m_EconomyService.UpdateBalanceAsync(targetUser.Id, amount);
            if (success)
            {
                var currencySymbol = m_Configuration.GetValue<string>("Economy:CurrencySymbol", "$");
                var action = amount >= 0 ? "added to" : "taken from";
                var absoluteAmount = Math.Abs(amount);

                await Context.Actor.PrintMessageAsync($"{absoluteAmount}{currencySymbol} has been {action} {targetUser.DisplayName}'s balance.");
                
                if (targetUser is UnturnedUser unturnedUser)
                {
                    await unturnedUser.PrintMessageAsync($"An administrator has {(amount >= 0 ? "added" : "taken")} {absoluteAmount}{currencySymbol} {(amount >= 0 ? "to" : "from")} your balance.");
                }
            }
            else
            {
                await Context.Actor.PrintMessageAsync("Failed to update balance.");
            }
        }
    }
}
