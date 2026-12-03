using UEssentialsOpenMod.Extensions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Localization;
using OpenMod.Core.Commands;
using OpenMod.API.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Players;
using OpenMod.Unturned.Users;
using OpenMod.UnityEngine.Extensions;
using SDG.Unturned;
using UEssentialsOpenMod.Services;
using UnityEngine;

using Cysharp.Threading.Tasks;

namespace UEssentialsOpenMod.Commands
{
    [Command("vretrieve")]
    [CommandDescription("Retrieves a stored vehicle")]
    [CommandSyntax("<number>")]
    public class CommandVRetrieve : UnturnedCommand
    {
        private readonly IVehicleStorageService m_VehicleStorageService;
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;
        private readonly UEssentialsConfiguration m_Configuration;

        public CommandVRetrieve(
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

            if (Context.Parameters.Count == 0)
            {
                throw new CommandWrongUsageException(Context);
            }

            if (!Context.Parameters.TryGet<int>(0, out var index) || index <= 0)
            {
                await unturnedPlayer.PrintHintAsync("Invalid vehicle number.");
                return;
            }

            var stored = await m_VehicleStorageService.GetStoredVehiclesAsync(unturnedPlayer.SteamId.ToString());
            if (index > stored.Count)
            {
                await unturnedPlayer.PrintHintAsync("Vehicle not found. You have " + stored.Count + " vehicles stored.");
                return;
            }

            var data = stored[index - 1];
            
            await UniTask.SwitchToMainThread();

            var asset = Assets.find(EAssetType.VEHICLE, data.AssetId) as VehicleAsset;
            if (asset == null)
            {
                // Fallback: try finding by name if ID fails (unlikely but possible if IDs changed)
                var allVehicleAssets = new List<VehicleAsset>();
                Assets.find(allVehicleAssets);
                asset = allVehicleAssets.FirstOrDefault(v => v.vehicleName.Equals(data.Name, StringComparison.OrdinalIgnoreCase));
                
                if (asset == null)
                {
                    await UniTask.SwitchToThreadPool();
                    await unturnedPlayer.PrintHintAsync($"Error: Vehicle asset with ID {data.AssetId} ({data.Name}) not found on server.");
                    return;
                }
            }

            // Update data.AssetId in case it was found via fallback
            data.AssetId = asset.id;

            // Spawn vehicle slightly in front of player and slightly above ground to avoid obstruction
            var spawnPos = unturnedPlayer.Player.transform.position + unturnedPlayer.Player.transform.forward * 4f + Vector3.up * 0.5f;
            var vehicle = VehicleManager.spawnVehicleV2(data.AssetId, spawnPos, unturnedPlayer.Player.transform.rotation);
            
            if (vehicle == null)
            {
                // Try higher up
                vehicle = VehicleManager.spawnVehicleV2(data.AssetId, spawnPos + Vector3.up * 1.5f, unturnedPlayer.Player.transform.rotation);
            }
            
            if (vehicle == null)
            {
                // Try at player position with offset
                vehicle = VehicleManager.spawnVehicleV2(data.AssetId, unturnedPlayer.Player.transform.position + Vector3.up * 2f, unturnedPlayer.Player.transform.rotation);
            }

            if (vehicle == null)
            {
                await UniTask.SwitchToThreadPool();
                await unturnedPlayer.PrintHintAsync(m_StringLocalizer["vretrieve:spawn_failed"]);
                return;
            }

            // Restore data
            vehicle.askFillFuel(data.Fuel);
            vehicle.askRepair(data.Health);
            vehicle.batteryCharge = data.BatteryCharge;
            // Headlights and sirens might need RPC calls to sync correctly
            // For now just set fields
            vehicle.tellHeadlights(data.HeadlightsOn);
            vehicle.tellSirens(data.SirensOn);

            if (data.TrunkItems.Count > 0 && vehicle.trunkItems != null)
            {
                foreach (var itemData in data.TrunkItems)
                {
                    var item = new Item(itemData.Id, itemData.Amount, itemData.Quality, itemData.State);
                    vehicle.trunkItems.addItem(itemData.X, itemData.Y, itemData.Rot, item);
                }
            }

            stored.RemoveAt(index - 1);
            await m_VehicleStorageService.SaveVehiclesAsync(unturnedPlayer.SteamId.ToString(), stored);

            await UniTask.SwitchToThreadPool();
            await unturnedPlayer.PrintHintAsync(m_StringLocalizer["vretrieve:success", new { Name = data.Name ?? data.AssetId.ToString() }]);
        }
    }
}
