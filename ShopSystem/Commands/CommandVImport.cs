using System;
using System.Collections.Generic;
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
    [Command("vimport")]
    [CommandDescription("Import all vehicles into the shop with a default price")]
    [CommandSyntax("<defaultPrice> [categoryFilter]")]
    [CommandActor(typeof(OpenMod.Unturned.Users.UnturnedUser))]
    public class CommandVImport : UnturnedCommand
    {
        private readonly IShopService m_ShopService;
        private readonly IStringLocalizer m_StringLocalizer;

        public CommandVImport(
            IShopService shopService,
            IStringLocalizer stringLocalizer,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_ShopService = shopService;
            m_StringLocalizer = stringLocalizer;
        }

        protected override async UniTask OnExecuteAsync()
        {
            if (Context.Parameters.Count < 1)
            {
                throw new CommandWrongUsageException(Context);
            }

            if (!decimal.TryParse(Context.Parameters[0], out var defaultPrice))
            {
                throw new CommandWrongUsageException(Context);
            }

            string? categoryFilter = Context.Parameters.Count > 1 ? Context.Parameters[1] : null;

            await Context.Actor.PrintMessageAsync("Starting vehicle import, please wait...");

            var allVehicles = new List<VehicleAsset>();
            Assets.find(allVehicles);

            int count = 0;
            foreach (var asset in allVehicles)
            {
                // Simple filter by name if filter provided
                if (categoryFilter != null && !asset.vehicleName.Contains(categoryFilter, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                await m_ShopService.AddOrUpdateVehicleAsync(asset.id, asset.vehicleName, defaultPrice);
                count++;
            }

            await Context.Actor.PrintMessageAsync($"Successfully imported {count} vehicles into the shop with price {defaultPrice}.");
        }
    }
}
