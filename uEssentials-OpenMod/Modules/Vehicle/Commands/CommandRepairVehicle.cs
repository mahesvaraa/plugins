#nullable enable
using UEssentialsOpenMod.Extensions;
using Cysharp.Threading.Tasks;
using OpenMod.API.Commands;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using System;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Configuration;
using SDG.Unturned;
using UnityEngine;
using UEssentialsOpenMod;
using System.Linq;
using OpenMod.Unturned.Vehicles;

using OpenMod.Core.Permissions;

namespace UEssentialsOpenMod.Modules.Vehicle.Commands
{
    [Command("repairvehicle")]
    [CommandDescription("Repairs the current vehicle or all vehicles.")]
    [RegisterCommandPermission("uessentials.repairvehicle")]
    [RegisterCommandPermission("uessentials.repairvehicle.all")]
    [CommandAlias("repairveh")]
    [CommandAlias("repv")]
    public class CommandRepairVehicle : UnturnedCommand
    {
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;
        private readonly IConfiguration m_Configuration;

        public CommandRepairVehicle(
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
                await CheckPermissionAsync("uessentials.repairvehicle");
                if (Context.Actor is not UnturnedUser user)
                {
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["CONSOLE_CANNOT_EXECUTE"]);
                    return;
                }

                await UniTask.SwitchToMainThread();
                var currentVehicle = user.Player.Player.movement.getVehicle();

                if (currentVehicle != null)
                {
                    VehicleManager.sendVehicleHealth(currentVehicle, currentVehicle.asset.health);

                    for (byte i = 0; i < currentVehicle.tires.Length; i++)
                    {
                        currentVehicle.askRepairTire(i);
                    }
                    await user.PrintHintAsync(m_StringLocalizer["VEHICLE_REPAIRED"]);
                }
                else
                {
                    await user.PrintHintAsync(m_StringLocalizer["NOT_IN_VEHICLE"]);
                }
            }
            else if (Context.Parameters.Count == 1 && Context.Parameters[0].Equals("all", StringComparison.OrdinalIgnoreCase))
            {
                await CheckPermissionAsync("uessentials.repairvehicle.all");

                await UniTask.SwitchToMainThread();
                var repairedCount = 0;
                foreach (var vehicle in VehicleManager.vehicles.Where(v => !v.isExploded && !v.isUnderwater))
                {
                    VehicleManager.sendVehicleHealth(vehicle, vehicle.asset.health);
                    for (byte i = 0; i < vehicle.tires.Length; i++)
                    {
                        vehicle.askRepairTire(i);
                    }
                    repairedCount++;
                }
                await Context.Actor.PrintHintAsync(m_StringLocalizer["VEHICLE_REPAIRED_ALL", repairedCount]);
            }
            else
            {
                throw new CommandWrongUsageException(Context);
            }
        }
    }
}


