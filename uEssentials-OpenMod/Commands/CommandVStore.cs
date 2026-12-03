using UEssentialsOpenMod.Extensions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Localization;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Players;
using OpenMod.Unturned.Users;
using SDG.Unturned;
using UEssentialsOpenMod.Services;

using Cysharp.Threading.Tasks;

namespace UEssentialsOpenMod.Commands
{
    [Command("vstore")]
    [CommandDescription("Stores the vehicle you are driving")]
    public class CommandVStore : UnturnedCommand
    {
        private readonly IVehicleStorageService m_VehicleStorageService;
        private readonly UEssentialsConfiguration m_Configuration;
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;

        public CommandVStore(
            IVehicleStorageService vehicleStorageService,
            IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_VehicleStorageService = vehicleStorageService;
            m_StringLocalizer = stringLocalizer;
            m_Configuration = (UEssentialsConfiguration)serviceProvider.GetService(typeof(UEssentialsConfiguration))!;
        }

        protected override async UniTask OnExecuteAsync()
        {
            var unturnedPlayer = (Context.Actor as UnturnedUser)?.Player ?? (Context.Actor as UnturnedPlayer);
            if (unturnedPlayer == null)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["common:player_only"]);
                return;
            }
            
            await UniTask.SwitchToMainThread();
            var vehicle = unturnedPlayer.Player.movement.getVehicle();

            if (vehicle == null)
            {                await UniTask.SwitchToThreadPool();
                // List stored vehicles if not in one
                var storedVehicles = await m_VehicleStorageService.GetStoredVehiclesAsync(unturnedPlayer.SteamId.ToString());
                if (storedVehicles.Count == 0)
                {
                    await unturnedPlayer.PrintHintAsync(m_StringLocalizer["vstore:no_vehicle"]);
                    return;
                }

                await unturnedPlayer.PrintHintAsync(m_StringLocalizer["vstore:list_header"]);
                for (int i = 0; i < storedVehicles.Count; i++)
                {
                    var v = storedVehicles[i];
                    await unturnedPlayer.PrintHintAsync(m_StringLocalizer["vstore:list_entry", new { Index = i + 1, Name = v.Name ?? v.AssetId.ToString(), Date = v.StoredAt }]);
                }
                await unturnedPlayer.PrintHintAsync(m_StringLocalizer["vstore:list_footer"]);
                return;
            }

            // Check if player is driver
            if (vehicle.passengers[0].player != null && vehicle.passengers[0].player.playerID.steamID != unturnedPlayer.SteamId)
            {
                await UniTask.SwitchToThreadPool();
                await unturnedPlayer.PrintHintAsync(m_StringLocalizer["vstore:not_driver"]);
                return;
            }

            var stored = await m_VehicleStorageService.GetStoredVehiclesAsync(unturnedPlayer.SteamId.ToString());
            if (stored.Count >= m_Configuration.Vault.MaxStoredVehicles)
            {
                await UniTask.SwitchToThreadPool();
                await unturnedPlayer.PrintHintAsync(m_StringLocalizer["vstore:limit_reached", new { Max = m_Configuration.Vault.MaxStoredVehicles }]);
                return;
            }

            var data = new StoredVehicleData
            {
                AssetId = vehicle.asset.id,
                Health = vehicle.health,
                Fuel = vehicle.fuel,
                BatteryCharge = vehicle.batteryCharge,
                HeadlightsOn = vehicle.headlightsOn,
                SirensOn = vehicle.sirensOn,
                StoredAt = DateTime.Now,
                Name = vehicle.asset.vehicleName
            };

            if (vehicle.trunkItems != null)
            {
                data.TrunkWidth = vehicle.trunkItems.width;
                data.TrunkHeight = vehicle.trunkItems.height;
                for (byte i = 0; i < vehicle.trunkItems.getItemCount(); i++)
                {
                    var jar = vehicle.trunkItems.getItem(i);
                    data.TrunkItems.Add(new StoredVehicleItemData
                    {
                        Id = jar.item.id,
                        Amount = jar.item.amount,
                        Quality = jar.item.quality,
                        State = jar.item.state,
                        X = jar.x,
                        Y = jar.y,
                        Rot = jar.rot
                    });
                }
            }

            stored.Add(data);
            await m_VehicleStorageService.SaveVehiclesAsync(unturnedPlayer.SteamId.ToString(), stored);
            
            // Remove vehicle from world
            VehicleManager.askVehicleDestroy(vehicle);
            
            await UniTask.SwitchToThreadPool();
            await unturnedPlayer.PrintHintAsync(m_StringLocalizer["vstore:success", new { Name = data.Name }]);
        }
    }
}
