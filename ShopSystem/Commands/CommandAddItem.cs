using System;
using System.Threading.Tasks;
using Microsoft.Extensions.Localization;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using ShopSystem.Services;
using Cysharp.Threading.Tasks;
using SDG.Unturned;

namespace ShopSystem.Commands
{
    [Command("additem")]
    [CommandDescription("Add or update an item in the shop")]
    [CommandSyntax("<itemId> <buyPrice> <sellPrice>")]
    [CommandActor(typeof(OpenMod.Unturned.Users.UnturnedUser))]
    public class CommandAddItem : UnturnedCommand
    {
        private readonly IShopService m_ShopService;
        private readonly IStringLocalizer m_StringLocalizer;

        public CommandAddItem(
            IShopService shopService,
            IStringLocalizer stringLocalizer,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_ShopService = shopService;
            m_StringLocalizer = stringLocalizer;
        }

        protected override async UniTask OnExecuteAsync()
        {
            if (Context.Parameters.Count < 3)
            {
                throw new CommandWrongUsageException(Context);
            }

            if (!ushort.TryParse(Context.Parameters[0], out var itemId) ||
                !decimal.TryParse(Context.Parameters[1], out var buyPrice) ||
                !decimal.TryParse(Context.Parameters[2], out var sellPrice))
            {
                throw new CommandWrongUsageException(Context);
            }

            var asset = Assets.find(EAssetType.ITEM, itemId) as ItemAsset;
            if (asset == null)
            {
                await Context.Actor.PrintMessageAsync(m_StringLocalizer["common:not_found", itemId]);
                return;
            }

            await m_ShopService.AddOrUpdateItemAsync(itemId, asset.itemName, buyPrice, sellPrice);
            await Context.Actor.PrintMessageAsync($"Item {asset.itemName} ({itemId}) added/updated in shop. Buy: {buyPrice}, Sell: {sellPrice}");
        }
    }
}
