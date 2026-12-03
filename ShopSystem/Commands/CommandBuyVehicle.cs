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
    [Command("buyv")]
    [CommandDescription("Buy a vehicle from the shop")]
    [CommandSyntax("<vehicleId/Name>")]
    [CommandActor(typeof(UnturnedUser))]
    public class CommandBuyVehicle : UnturnedCommand
    {
        private readonly IShopService m_ShopService;
        private readonly IEconomyService m_EconomyService;
        private readonly IConfiguration m_Configuration;
        private readonly IStringLocalizer m_StringLocalizer;

        public CommandBuyVehicle(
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
            var user = (UnturnedUser)Context.Actor;

            if (Context.Parameters.Count < 1)
            {
                throw new CommandWrongUsageException(Context);
            }

            var input = Context.Parameters[0];
            ushort vehicleId;
            VehicleAsset? asset = null;

            if (ushort.TryParse(input, out vehicleId))
            {
                asset = Assets.find(EAssetType.VEHICLE, vehicleId) as VehicleAsset;
            }
            else
            {
                // Search by name
                var vehicles = new System.Collections.Generic.List<VehicleAsset>();
                Assets.find(vehicles);
                asset = vehicles.Find(va => va.vehicleName.Contains(input, StringComparison.OrdinalIgnoreCase));
                if (asset != null) vehicleId = asset.id;
            }

            if (asset == null)
            {
                await user.PrintMessageAsync(m_StringLocalizer["common:not_found", input]);
                return;
            }

            var dbVehicle = await m_ShopService.GetVehicleAsync(vehicleId);
            if (dbVehicle == null)
            {
                await user.PrintMessageAsync("This vehicle is not in the shop.");
                return;
            }

            var price = dbVehicle.Price;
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
                VehicleTool.giveVehicle(user.Player.Player, vehicleId);
                await UniTask.SwitchToThreadPool();

                var currencySymbol = m_Configuration.GetValue<string>("Economy:CurrencySymbol", "$");
                await user.PrintMessageAsync($"You bought {asset.vehicleName} for {price}{currencySymbol}!");
            }
            else
            {
                await user.PrintMessageAsync("Transaction failed.");
            }
        }
    }
}
