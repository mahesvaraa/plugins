#nullable enable
using Cysharp.Threading.Tasks;
using OpenMod.API.Commands;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using UEssentialsOpenMod.Extensions;
using OpenMod.Unturned.Users;
using OpenMod.UnityEngine.Extensions;
using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Configuration;
using SDG.Unturned;
using UnityEngine;
using OpenMod.Unturned.Vehicles;
using OpenMod.Core.Permissions;

namespace UEssentialsOpenMod.Modules.Vehicle.Commands
{
    [Command("spawnvehicle")]
    [CommandDescription("Spawns a vehicle at a given position or player's location.")]
    [CommandSyntax("<id|name> [player|x y z] [#color]")]
    [CommandAlias("spawnveh")]
    [CommandAlias("v")]
    [RegisterCommandPermission("uessentials.spawnvehicle")]
    [RegisterCommandPermission("uessentials.spawnvehicle.other")]
    [RegisterCommandPermission("uessentials.spawnvehicle.coords")]
    public class CommandSpawnVehicle : UnturnedCommand
    {
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;
        private readonly IConfiguration m_Configuration;
        private readonly IUnturnedUserDirectory m_UnturnedUserDirectory;

        public CommandSpawnVehicle(
            IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer,
            IConfiguration configuration,
            IUnturnedUserDirectory unturnedUserDirectory,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_StringLocalizer = stringLocalizer;
            m_Configuration = configuration;
            m_UnturnedUserDirectory = unturnedUserDirectory;
        }

        protected override async UniTask OnExecuteAsync()
        {
            if (Context.Parameters.Count < 1)
            {
                throw new CommandWrongUsageException(Context);
            }

            string rawVehicleId = Context.Parameters[0];
            UnturnedUser? targetPlayer = null;
            Vector3 position = Vector3.zero;
            bool spawnAtPlayer = false;
            Color32? paintColor = null;

            int effectiveParamCount = Context.Parameters.Count;

            // Check if last parameter is a color (starts with #)
            if (Context.Parameters.Count > 1)
            {
                string lastParam = Context.Parameters[Context.Parameters.Count - 1];
                if (lastParam.StartsWith("#"))
                {
                    if (ColorUtility.TryParseHtmlString(lastParam, out Color color))
                    {
                        paintColor = color;
                        effectiveParamCount--;
                    }
                }
            }

            if (effectiveParamCount == 1)
            {
                await CheckPermissionAsync("uessentials.spawnvehicle");
                if (Context.Actor is UnturnedUser actorPlayer)
                {
                    targetPlayer = actorPlayer;
                    spawnAtPlayer = true;
                }
                else
                {
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["CONSOLE_CANNOT_EXECUTE"]);
                    return;
                }
            }
            else if (effectiveParamCount == 2)
            {
                await CheckPermissionAsync("uessentials.spawnvehicle.other");
                var playerName = Context.Parameters[1];
                targetPlayer = m_UnturnedUserDirectory.FindUser(playerName, OpenMod.API.Users.UserSearchMode.FindByNameOrId) as UnturnedUser;
                if (targetPlayer == null)
                {
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["PLAYER_NOT_FOUND", playerName]);
                    return;
                }
                spawnAtPlayer = true;
            }
            else if (effectiveParamCount == 4)
            {
                await CheckPermissionAsync("uessentials.spawnvehicle.coords");
                if (!float.TryParse(Context.Parameters[1], out float x) ||
                    !float.TryParse(Context.Parameters[2], out float y) ||
                    !float.TryParse(Context.Parameters[3], out float z))
                {
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["INVALID_COORDS", Context.Parameters[1], Context.Parameters[2], Context.Parameters[3]]);
                    return;
                }
                position = new Vector3(x, y, z);
            }
            else
            {
                throw new CommandWrongUsageException(Context);
            }

            await UniTask.SwitchToMainThread();

            CommandWindow.Log($"Attempting to find vehicle asset for: {rawVehicleId}");

            List<VehicleAsset> allVehicles = new List<VehicleAsset>();
            Assets.find<VehicleAsset>(allVehicles);
            CommandWindow.Log($"Total vehicle assets loaded: {allVehicles.Count}");

            VehicleAsset? vehicleAsset = null;

            if (ushort.TryParse(rawVehicleId, out ushort vehicleId))
            {
                vehicleAsset = allVehicles.FirstOrDefault(v => v.id == vehicleId);
                if (vehicleAsset == null)
                {
                    // Try legacy find as fallback
                    var asset = Assets.find(EAssetType.VEHICLE, vehicleId);
                    if (asset is VehicleAsset va)
                    {
                        vehicleAsset = va;
                    }
                    else if (asset is VehicleRedirectorAsset redirector)
                    {
                        vehicleAsset = redirector.TargetVehicle.Find();
                    }
                }
            }

            if (vehicleAsset == null)
            {
                // Find by name
                vehicleAsset = allVehicles.FirstOrDefault(v => 
                    (v.vehicleName != null && v.vehicleName.Contains(rawVehicleId, StringComparison.OrdinalIgnoreCase)) || 
                    (v.name != null && v.name.Contains(rawVehicleId, StringComparison.OrdinalIgnoreCase)));
            }

            if (vehicleAsset == null)
            {
                // Try GUID
                if (Guid.TryParse(rawVehicleId, out Guid guid))
                {
                    var asset = Assets.find(guid);
                    if (asset is VehicleAsset va)
                    {
                        vehicleAsset = va;
                    }
                    else if (asset is VehicleRedirectorAsset redirector)
                    {
                        vehicleAsset = redirector.TargetVehicle.Find();
                    }
                }
            }

            if (vehicleAsset == null)
            {
                CommandWindow.LogWarning($"Vehicle asset not found: {rawVehicleId}");
                await Context.Actor.PrintHintAsync(m_StringLocalizer["INVALID_VEHICLE_ID", rawVehicleId]);
                return;
            }

            CommandWindow.Log($"Found vehicle asset: {vehicleAsset.vehicleName} (ID: {vehicleAsset.id}, GUID: {vehicleAsset.GUID})");

            var config = m_Configuration.Get<UEssentialsConfiguration>();
            bool hasBypass = true;
            if (config != null && config.VehicleBlacklist != null && config.VehicleBlacklist.Contains(vehicleId))
            {
                await UniTask.SwitchToThreadPool();
                hasBypass = await Context.Actor.HasPermissionAsync("uessentials.bypass.blacklist.vehicle");
                await UniTask.SwitchToMainThread();
            }

            if (!hasBypass)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["BLACKLISTED_VEHICLE", vehicleAsset.vehicleName]);
                return;
            }

            if (config != null && config.VehicleFeatures.MaxPersonalVehicles > 0)
            {
                await UniTask.SwitchToThreadPool();
                bool hasLimitBypass = await Context.Actor.HasPermissionAsync("uessentials.bypass.limit.vehicle");
                await UniTask.SwitchToMainThread();

                if (!hasLimitBypass && targetPlayer != null)
                {
                    int ownedVehicles = 0;
                    foreach (var v in VehicleManager.vehicles)
                    {
                        if (v.lockedOwner == targetPlayer.SteamId)
                {
                    ownedVehicles++;
                }
                    }

                    if (ownedVehicles >= config.VehicleFeatures.MaxPersonalVehicles)
                    {
                        await Context.Actor.PrintHintAsync(m_StringLocalizer["VEHICLE_LIMIT_EXCEEDED", config.VehicleFeatures.MaxPersonalVehicles]);
                        return;
                    }
                }
            }

            if (spawnAtPlayer && targetPlayer != null)
            {
                position = VehicleTool.GetPositionForVehicle(targetPlayer.Player.Player);
            }

            InteractableVehicle? vehicle = VehicleManager.spawnVehicleV2(vehicleAsset, position, targetPlayer?.Player.Player.transform.rotation ?? Quaternion.identity, paintColor);

            if (vehicle != null)
            {
                CommandWindow.Log($"Spawning vehicle {vehicleAsset.id} (GUID: {vehicleAsset.GUID}) for {Context.Actor.DisplayName} with color {paintColor}");
                if (spawnAtPlayer && targetPlayer != null)
                {
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["SPAWNED_VEHICLE_AT_PLAYER", targetPlayer.DisplayName]);
                }
                else
                {
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["SPAWNED_VEHICLE_AT_POSITION", position.x, position.y, position.z]);
                }
            }
            else
            {
                await Context.Actor.PrintHintAsync($"Failed to spawn vehicle {vehicleAsset.id}. Position: {position}");
            }
        }
    }
}


