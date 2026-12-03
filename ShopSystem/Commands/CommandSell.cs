using System;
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
    [Command("sell")]
    [CommandDescription("Sell items from your inventory by ID")]
    [CommandSyntax("<id> [amount]")]
    public class CommandSell : UnturnedCommand
    {
        private readonly IShopService m_ShopService;
        private readonly IEconomyService m_EconomyService;
        private readonly IConfiguration m_Configuration;
        private readonly IStringLocalizer m_StringLocalizer;

        public CommandSell(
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

            if (Context.Parameters.Count == 0)
            {
                throw new CommandWrongUsageException(Context);
            }

            if (!ushort.TryParse(Context.Parameters[0], out ushort itemId))
            {
                await Context.Actor.PrintMessageAsync(m_StringLocalizer["common:invalid_id"]);
                return;
            }

            int amountToSell = 1;
            if (Context.Parameters.Count > 1)
            {
                if (!int.TryParse(Context.Parameters[1], out amountToSell) || amountToSell <= 0)
                {
                    await Context.Actor.PrintMessageAsync(m_StringLocalizer["common:invalid_amount"]);
                    return;
                }
            }

            var dbItem = await m_ShopService.GetItemAsync(itemId);
            if (dbItem == null || dbItem.SellPrice <= 0)
            {
                await user.PrintMessageAsync(m_StringLocalizer["shop:item_not_in_shop"]);
                return;
            }

            decimal sellPrice = dbItem.SellPrice;
            int actualSold = 0;
            string itemName = $"ID {itemId}";

            await UniTask.SwitchToMainThread();
            var inventory = user.Player.Player.inventory;
            var equipment = user.Player.Player.equipment;

            // Find item name from asset
            var asset = (ItemAsset)Assets.find(EAssetType.ITEM, itemId);
            if (asset != null)
            {
                itemName = asset.itemName;
            }

            // Check if item is in hand and dequip if it matches itemId
            if (equipment.asset != null && equipment.asset.id == itemId)
            {
                byte handPage = equipment.equippedPage;
                byte handX = equipment.equipped_x;
                byte handY = equipment.equipped_y;
                byte handIndex = inventory.getIndex(handPage, handX, handY);

                if (handIndex != 255)
                {
                    equipment.dequip();
                    inventory.removeItem(handPage, handIndex);
                    actualSold++;
                }
            }

            // Search for more items in inventory
            if (actualSold < amountToSell)
            {
                for (byte page = 0; page < PlayerInventory.PAGES - 1; page++)
                {
                    if (page == PlayerInventory.AREA || page == PlayerInventory.STORAGE) continue;
                    
                    var itemCount = inventory.getItemCount(page);
                    for (byte i = (byte)(itemCount - 1); i >= 0 && i < 255; i--)
                    {
                        if (actualSold >= amountToSell) break;
                        
                        var jar = inventory.getItem(page, i);
                        if (jar != null && jar.item.id == itemId)
                        {
                            inventory.removeItem(page, i);
                            actualSold++;
                        }
                    }
                    if (actualSold >= amountToSell) break;
                }
            }
            await UniTask.SwitchToThreadPool();

            if (actualSold > 0)
            {
                decimal totalEarned = sellPrice * actualSold;
                await m_EconomyService.UpdateBalanceAsync(user.SteamId.ToString(), totalEarned);
                var currencySymbol = m_Configuration.GetValue<string>("Economy:CurrencySymbol", "$");
                await user.PrintMessageAsync(m_StringLocalizer["shop:sold", itemName, totalEarned, currencySymbol]);
            }
            else
            {
                await user.PrintMessageAsync(m_StringLocalizer["shop:no_items_to_sell"]);
            }
        }
    }
}
