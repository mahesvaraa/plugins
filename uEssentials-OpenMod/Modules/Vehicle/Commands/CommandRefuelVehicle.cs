#nullable enable
using UEssentialsOpenMod.Extensions;
using System;
using System.Linq;
using Cysharp.Threading.Tasks;
using OpenMod.API.Commands;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Localization;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using SDG.Unturned;
using UEssentialsOpenMod;
using OpenMod.Core.Permissions;

namespace UEssentialsOpenMod.Modules.Vehicle.Commands
{
    [Command("refuelvehicle")]
    [CommandDescription("Refuels the current vehicle or all vehicles.")]
    [RegisterCommandPermission("uessentials.refuelvehicle")]
    [RegisterCommandPermission("uessentials.refuelvehicle.all")]
    [CommandAlias("refuelveh")]
    [CommandAlias("refv")]
    public class CommandRefuelVehicle : UnturnedCommand
    {
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;
        private readonly IConfiguration m_Configuration;

        public CommandRefuelVehicle(
            IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer,
            IConfiguration configuration,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_StringLocalizer = stringLocalizer;
            m_Configuration = configuration;
        }

        protected override async UniTask OnExecuteAsync()
        {
            if (Context.Parameters.Count == 0)
            {
                await CheckPermissionAsync("uessentials.refuelvehicle");
                if (Context.Actor is not UnturnedUser user)
                {
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["CONSOLE_CANNOT_EXECUTE"]);
                    return;
                }

                await UniTask.SwitchToMainThread();
                var currentVeh = user.Player.Player.movement.getVehicle();

                if (currentVeh != null)
                {
                    RefuelVehicle(currentVeh);
                    await user.PrintHintAsync(m_StringLocalizer["VEHICLE_REFUELED"]);
                }
                else
                {
                    await user.PrintHintAsync(m_StringLocalizer["NOT_IN_VEHICLE"]);
                }
            }
            else if (Context.Parameters.Count == 1 && Context.Parameters[0].Equals("all", StringComparison.OrdinalIgnoreCase))
            {
                await CheckPermissionAsync("uessentials.refuelvehicle.all");

                await UniTask.SwitchToMainThread();
                var refueledCount = 0;
                foreach (var vehicle in VehicleManager.vehicles.Where(veh => !veh.isExploded && !veh.isUnderwater))
                {
                    RefuelVehicle(vehicle);
                    refueledCount++;
                }
                await Context.Actor.PrintHintAsync(m_StringLocalizer["VEHICLE_REFUELED_ALL", refueledCount]);
            }
            else
            {
                throw new CommandWrongUsageException(Context);
            }
        }

        private void RefuelVehicle(InteractableVehicle veh)
        {
            VehicleManager.sendVehicleFuel(veh, veh.asset.fuel);
        }
    }
}



