using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Localization;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using ShopSystem.Services;
using Cysharp.Threading.Tasks;
using SDG.Unturned;

namespace ShopSystem.Commands
{
    [Command("buy")]
    [CommandDescription("Buy an item or vehicle from the shop")]
    [CommandSyntax("<item/v.vehicle> [amount]")]
    public class CommandBuy : UnturnedCommand
    {
        private readonly IShopService m_ShopService;
        private readonly IEconomyService m_EconomyService;
        private readonly IConfiguration m_Configuration;
        private readonly IStringLocalizer m_StringLocalizer;

        public CommandBuy(
            IShopService shopService,
            IEconomyService economyService,
            IConfiguration configuration,
            IStringLocalizer stringLocalizer,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_ShopService = shopService;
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

            if (Context.Parameters.Count < 1)
            {
                throw new CommandWrongUsageException(Context);
            }

            var input = Context.Parameters[0];
            byte amount = 1;
            if (Context.Parameters.Count > 1)
            {
                byte.TryParse(Context.Parameters[1], out amount);
            }

            // Buy Item
            ushort itemId;
            ItemAsset? asset = null;

            if (ushort.TryParse(input, out itemId))
            {
                asset = Assets.find(EAssetType.ITEM, itemId) as ItemAsset;
            }
            else
            {
                // Search by name
                var items = new List<ItemAsset>();
                Assets.find(items);
                asset = items.FirstOrDefault(ia => ia.itemName.Contains(input, StringComparison.OrdinalIgnoreCase));
                if (asset != null) itemId = asset.id;
            }

            if (asset == null)
            {
                await user.PrintMessageAsync(m_StringLocalizer["common:not_found", input]);
                return;
            }

            var dbItem = await m_ShopService.GetItemAsync(itemId);
            if (dbItem == null)
            {
                await user.PrintMessageAsync(m_StringLocalizer["shop:item_not_in_shop"]);
                return;
            }

            var price = dbItem.BuyPrice * amount;
            var balance = await m_EconomyService.GetBalanceAsync(user.SteamId.ToString());

            if (balance < price)
            {
                await user.PrintMessageAsync(m_StringLocalizer["economy:not_enough_money", price, balance]);
                return;
            }

            var success = await m_EconomyService.UpdateBalanceAsync(user.SteamId.ToString(), -price);
            if (success)
            {
                await UniTask.SwitchToMainThread();
                for (int i = 0; i < amount; i++)
                {
                    user.Player.Player.inventory.forceAddItem(new Item(itemId, true), true);
                }
                await UniTask.SwitchToThreadPool();

                var currencySymbol = m_Configuration.GetValue<string>("Economy:CurrencySymbol", "$");
                await user.PrintMessageAsync(m_StringLocalizer["shop:bought_item", amount, asset.itemName, price, currencySymbol]);
            }
            else
            {
                await user.PrintMessageAsync("Transaction failed.");
            }
        }
    }
}
