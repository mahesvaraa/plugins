using System;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Localization;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Players;
using OpenMod.Unturned.Users;
using ShopSystem.Services;
using SDG.Unturned;
using Microsoft.Extensions.Configuration;

namespace ShopSystem.Commands
{
    [Command("cost")]
    [CommandDescription("Check the price of the item")]
    [CommandSyntax("[id]")]
    public class CommandCost : UnturnedCommand
    {
        private readonly IShopService m_ShopService;
        private readonly IStringLocalizer m_StringLocalizer;
        private readonly IConfiguration m_Configuration;

        public CommandCost(
            IShopService shopService,
            IStringLocalizer stringLocalizer,
            IConfiguration configuration,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_ShopService = shopService;
            m_StringLocalizer = stringLocalizer;
            m_Configuration = configuration;
        }

        protected override async UniTask OnExecuteAsync()
        {
            ushort itemId = 0;
            string? itemName = null;

            if (Context.Parameters.Count > 0)
            {
                if (!ushort.TryParse(Context.Parameters[0], out itemId))
                {
                    await Context.Actor.PrintMessageAsync(m_StringLocalizer["common:invalid_id"]);
                    return;
                }
            }
            else
            {
                if (Context.Actor is not UnturnedUser user)
                {
                    await Context.Actor.PrintMessageAsync(m_StringLocalizer["common:player_only"]);
                    return;
                }

                await UniTask.SwitchToMainThread();
                var asset = user.Player.Player.equipment.asset;
                if (asset != null)
                {
                    itemId = asset.id;
                    itemName = asset.itemName;
                }
                await UniTask.SwitchToThreadPool();

                if (itemId == 0)
                {
                    await Context.Actor.PrintMessageAsync(m_StringLocalizer["cost:no_item"]);
                    return;
                }
            }

            var shopItem = await m_ShopService.GetItemAsync(itemId);
            var currency = m_Configuration.GetValue<string>("Economy:CurrencySymbol", "$");

            if (itemName == null)
            {
                await UniTask.SwitchToMainThread();
                var asset = (ItemAsset)Assets.find(EAssetType.ITEM, itemId);
                itemName = asset?.itemName ?? $"ID {itemId}";
                await UniTask.SwitchToThreadPool();
            }

            if (shopItem == null)
            {
                await Context.Actor.PrintMessageAsync(m_StringLocalizer["cost:not_in_shop", itemName]);
                return;
            }

            if (shopItem.BuyPrice > 0 && shopItem.SellPrice > 0)
            {
                await Context.Actor.PrintMessageAsync(m_StringLocalizer["cost:prices", itemName, shopItem.BuyPrice, shopItem.SellPrice, currency]);
            }
            else if (shopItem.BuyPrice > 0)
            {
                await Context.Actor.PrintMessageAsync(m_StringLocalizer["cost:buy_only", itemName, shopItem.BuyPrice, currency]);
            }
            else if (shopItem.SellPrice > 0)
            {
                await Context.Actor.PrintMessageAsync(m_StringLocalizer["cost:sell_only", itemName, shopItem.SellPrice, currency]);
            }
            else
            {
                await Context.Actor.PrintMessageAsync(m_StringLocalizer["cost:not_for_sale", itemName]);
            }
        }
    }
}
