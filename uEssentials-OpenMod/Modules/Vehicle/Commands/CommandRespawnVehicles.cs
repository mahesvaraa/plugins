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

using System.Reflection;

namespace UEssentialsOpenMod.Modules.Vehicle.Commands
{
    [Command("respawnvehicles")]
    [CommandAlias("rvehicles")]
    [CommandDescription("Respawn all dead vehicles.")]
    [RegisterCommandPermission("uessentials.respawnvehicles")]
    public class CommandRespawnVehicles : UnturnedCommand
    {
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;
        private readonly IConfiguration m_Configuration;

        public CommandRespawnVehicles(
            IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer,
            IConfiguration configuration,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_StringLocalizer = stringLocalizer;
            m_Configuration = configuration;
        }

        protected override async UniTask OnExecuteAsync()
        {
            await CheckPermissionAsync("uessentials.respawnvehicles");
            await UniTask.SwitchToMainThread();

            int count = VehicleManager.vehicles.Count;
            
            // Destroy all vehicles safely
            var vehicles = VehicleManager.vehicles.ToList();
            foreach (var vehicle in vehicles)
            {
                VehicleManager.askVehicleDestroy(vehicle);
            }

            // Force respawn all vehicles via reflection
            var method = typeof(VehicleManager).GetMethod("despawnAndRespawnVehicles", BindingFlags.Instance | BindingFlags.NonPublic);
            if (method != null)
            {
                for (int i = 0; i < VehicleManager.maxInstances; i++)
                {
                    method.Invoke(VehicleManager.instance, null);
                }
            }

            await Context.Actor.PrintHintAsync(m_StringLocalizer["RESPAWNED_VEHICLES", count]);
        }
    }
}


