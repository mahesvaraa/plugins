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
    [Command("addv")]
    [CommandDescription("Add or update a vehicle in the shop")]
    [CommandSyntax("<vehicleId> <price>")]
    [CommandActor(typeof(OpenMod.Unturned.Users.UnturnedUser))]
    public class CommandAddVehicle : UnturnedCommand
    {
        private readonly IShopService m_ShopService;
        private readonly IStringLocalizer m_StringLocalizer;

        public CommandAddVehicle(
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

            if (!ushort.TryParse(Context.Parameters[0], out var vehicleId) ||
                !decimal.TryParse(Context.Parameters[1], out var price))
            {
                throw new CommandWrongUsageException(Context);
            }

            var asset = Assets.find(EAssetType.VEHICLE, vehicleId) as VehicleAsset;
            if (asset == null)
            {
                await Context.Actor.PrintMessageAsync(m_StringLocalizer["common:not_found", vehicleId]);
                return;
            }

            await m_ShopService.AddOrUpdateVehicleAsync(vehicleId, asset.vehicleName, price);
            await Context.Actor.PrintMessageAsync($"Vehicle {asset.vehicleName} ({vehicleId}) added/updated in shop. Price: {price}");
        }
    }
}
