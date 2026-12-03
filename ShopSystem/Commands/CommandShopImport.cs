using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Localization;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using ShopSystem.Services;
using Cysharp.Threading.Tasks;
using SDG.Unturned;

namespace ShopSystem.Commands
{
    [Command("shopimport")]
    [CommandDescription("Import all items from the current asset library into the shop with default prices")]
    [CommandSyntax("<defaultBuyPrice> <defaultSellPrice> [category]")]
    public class CommandShopImport : UnturnedCommand
    {
        private readonly IShopService m_ShopService;
        private readonly IStringLocalizer m_StringLocalizer;

        public CommandShopImport(
            IShopService shopService,
            IStringLocalizer stringLocalizer,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_ShopService = shopService;
            m_StringLocalizer = stringLocalizer;
        }

        protected override async UniTask OnExecuteAsync()
        {
            if (Context.Parameters.Count < 2)
            {
                throw new CommandWrongUsageException(Context);
            }

            if (!decimal.TryParse(Context.Parameters[0], out var buyPrice) ||
                !decimal.TryParse(Context.Parameters[1], out var sellPrice))
            {
                throw new CommandWrongUsageException(Context);
            }

            string? categoryFilter = Context.Parameters.Count > 2 ? Context.Parameters[2] : null;

            await Context.Actor.PrintMessageAsync("Starting mass import... This might take a while.");

            var allItems = Assets.find(EAssetType.ITEM).OfType<ItemAsset>().ToList();
            int importedCount = 0;

            foreach (var asset in allItems)
            {
                // Если указана категория, фильтруем по ней
                if (categoryFilter != null)
                {
                    bool match = asset.type.ToString().Contains(categoryFilter, StringComparison.OrdinalIgnoreCase) ||
                                 asset.itemName.Contains(categoryFilter, StringComparison.OrdinalIgnoreCase);
                    if (!match) continue;
                }

                // Пропускаем предметы без имен
                if (string.IsNullOrEmpty(asset.itemName)) continue;

                await m_ShopService.AddOrUpdateItemAsync(asset.id, asset.itemName, buyPrice, sellPrice);
                importedCount++;
            }

            await Context.Actor.PrintMessageAsync($"Successfully imported {importedCount} items into the shop!");
        }
    }
}
