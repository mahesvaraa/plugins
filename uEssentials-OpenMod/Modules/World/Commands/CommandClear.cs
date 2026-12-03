#nullable enable
using UEssentialsOpenMod.Extensions;
using Cysharp.Threading.Tasks;
using OpenMod.API.Commands;
using OpenMod.API.Permissions;
using Microsoft.Extensions.Localization;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using OpenMod.Unturned.Players;
using SDG.Unturned;
using UnityEngine;
using System;
using System.Linq;
using System.Collections.Generic;
using OpenMod.Unturned.Vehicles;
using OpenMod.Unturned.Zombies;
using OpenMod.Core.Permissions;

namespace UEssentialsOpenMod.Modules.World.Commands
{
    [Command("clear")]
    [CommandDescription("Clears entities from the world. Usage: /clear <flags> [distance] or /clear confirm/abort.")]
    [RegisterCommandPermission("uessentials.clear.items")]
    [RegisterCommandPermission("uessentials.clear.vehicles")]
    [RegisterCommandPermission("uessentials.clear.zombies")]
    [RegisterCommandPermission("uessentials.clear.barricades")]
    [RegisterCommandPermission("uessentials.clear.structures")]
    public class CommandClear : UnturnedCommand
    {
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;
        private readonly IPermissionChecker m_PermissionChecker;
        private readonly IUnturnedUserDirectory m_UnturnedUserDirectory;

        private static readonly Dictionary<string, ClearSession> s_Sessions = new Dictionary<string, ClearSession>();

        private class ClearSession
        {
            public bool ClearItems;
            public bool ClearEmptyVehicles;
            public bool ClearZombies;
            public bool ClearBarricades;
            public bool ClearStructures;
            public int Distance;
            public int TotalCount;
        }

        public CommandClear(IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer, IPermissionChecker permissionChecker, IUnturnedUserDirectory unturnedUserDirectory, IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_StringLocalizer = stringLocalizer;
            m_PermissionChecker = permissionChecker;
            m_UnturnedUserDirectory = unturnedUserDirectory;
        }

        protected override async UniTask OnExecuteAsync()
        {
            if (Context.Parameters.Count == 0)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["CLEAR_HELP"]);
                return;
            }

            string actorId = Context.Actor.Id;
            string firstParam = Context.Parameters[0].ToLower();

            if (firstParam == "confirm")
            {
                if (s_Sessions.TryGetValue(actorId, out var session))
                {
                    s_Sessions.Remove(actorId);
                    await ExecuteClearAsync(session);
                }
                else
                {
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["CLEAR_NOTHING"]);
                }
                return;
            }

            if (firstParam == "abort")
            {
                if (s_Sessions.Remove(actorId))
                {
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["CLEAR_ABORTED"]);
                }
                else
                {
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["CLEAR_NOTHING"]);
                }
                return;
            }

            bool clearItems = false;
            bool clearEmptyVehicles = false;
            bool clearZombies = false;
            bool clearBarricades = false;
            bool clearStructures = false;

            int distance = -1;

            for (int i = 0; i < Context.Parameters.Count; i++)
            {
                string param = Context.Parameters[i].ToLower();
                switch (param)
                {
                    case "-i":
                    case "i":
                        clearItems = true; break;
                    case "-ev":
                    case "ev":
                    case "v":
                        clearEmptyVehicles = true; break;
                    case "-z":
                    case "z":
                        clearZombies = true; break;
                    case "-b":
                    case "b":
                        clearBarricades = true; break;
                    case "-s":
                    case "s":
                        clearStructures = true; break;
                    case "-a":
                    case "a":
                        clearItems = clearEmptyVehicles = clearZombies = clearBarricades = clearStructures = true;
                        break;
                    default:
                        if (!int.TryParse(param, out distance))
                        {
                            await Context.Actor.PrintHintAsync(m_StringLocalizer["INVALID_NUMBER", param]);
                            return;
                        }
                        if (distance < 1)
                        {
                            await Context.Actor.PrintHintAsync(m_StringLocalizer["NUMBER_BETWEEN", 1, int.MaxValue]);
                            return;
                        }
                        break;
                }
            }

            // Check permissions before switching to main thread
            if (clearItems) await CheckPermissionAsync("uessentials.clear.items");
            if (clearEmptyVehicles) await CheckPermissionAsync("uessentials.clear.vehicles");
            if (clearZombies) await CheckPermissionAsync("uessentials.clear.zombies");
            if (clearBarricades) await CheckPermissionAsync("uessentials.clear.barricades");
            if (clearStructures) await CheckPermissionAsync("uessentials.clear.structures");

            await UniTask.SwitchToMainThread();

            if (Context.Actor is UnturnedUser unturnedUser && unturnedUser.Player.Player.channel.owner.isAdmin)
            {
                // Console or admin can clear everything
            }
            else if (Context.Actor is UnturnedUser playerActor)
            {
                // Regular player, check for console-only flags
                if (clearEmptyVehicles || clearZombies || clearBarricades || clearStructures)
                {
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["CONSOLE_CANNOT_EXECUTE"]);
                    return;
                }
            }

            Vector3 origin = Context.Actor is UnturnedUser unturnedPlayer ? unturnedPlayer.Player.Player.transform.position : Vector3.zero;
            int totalCount = 0;

            if (clearItems)
            {
                if (distance > 0)
                {
                    var regionsInRange = new List<RegionCoordinate>();
                    Regions.getRegionsInRadius(origin, (float)distance, regionsInRange);
                    foreach (var regionCoord in regionsInRange)
                    {
                        var region = ItemManager.regions[regionCoord.x, regionCoord.y];
                        totalCount += region.items.Count(item => Vector3.Distance(item.point, origin) <= distance);
                    }
                }
                else
                {
                    for (byte x = 0; x < Regions.WORLD_SIZE; x++)
                        for (byte y = 0; y < Regions.WORLD_SIZE; y++)
                            totalCount += ItemManager.regions[x, y].items.Count;
                }
            }

            if (clearEmptyVehicles)
            {
                totalCount += VehicleManager.vehicles.Count(v => v != null && v.asset != null && v.passengers.All(p => p?.player == null) && (distance == -1 || Vector3.Distance(v.transform.position, origin) <= distance) && v.asset.id != 186 && v.asset.id != 187);
            }

            if (clearZombies)
            {
                totalCount += ZombieManager.regions.SelectMany(r => r.zombies).Count(z => z != null && (distance == -1 || Vector3.Distance(z.transform.position, origin) <= distance));
            }

            if (clearBarricades)
            {
                if (distance == -1)
                {
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["NUMBER_BETWEEN", 1, int.MaxValue]);
                    return;
                }
                for (byte x = 0; x < Regions.WORLD_SIZE; x++)
                    for (byte y = 0; y < Regions.WORLD_SIZE; y++)
                        totalCount += BarricadeManager.regions[x, y].drops.Count(d => d != null && d.model != null && Vector3.Distance(d.model.position, origin) <= distance);
                foreach (var vehicleRegion in BarricadeManager.vehicleRegions)
                    totalCount += vehicleRegion.drops.Count(d => d != null && d.model != null && Vector3.Distance(d.model.position, origin) <= distance);
            }

            if (clearStructures)
            {
                if (distance == -1)
                {
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["NUMBER_BETWEEN", 1, int.MaxValue]);
                    return;
                }
                for (byte x = 0; x < Regions.WORLD_SIZE; x++)
                    for (byte y = 0; y < Regions.WORLD_SIZE; y++)
                        totalCount += StructureManager.regions[x, y].drops.Count(d => d != null && d.model != null && Vector3.Distance(d.model.position, origin) <= distance);
            }

            s_Sessions[actorId] = new ClearSession
            {
                ClearItems = clearItems,
                ClearEmptyVehicles = clearEmptyVehicles,
                ClearZombies = clearZombies,
                ClearBarricades = clearBarricades,
                ClearStructures = clearStructures,
                Distance = distance,
                TotalCount = totalCount
            };

            await Context.Actor.PrintHintAsync(m_StringLocalizer["CLEAR_CONFIRM", totalCount]);
        }

        private async UniTask ExecuteClearAsync(ClearSession session)
        {
            await UniTask.SwitchToMainThread();
            Vector3 origin = Context.Actor is UnturnedUser unturnedPlayer ? unturnedPlayer.Player.Player.transform.position : Vector3.zero;

            if (session.ClearItems)
            {
                int removed = 0;
                if (session.Distance > 0)
                {
                    var regionsInRange = new List<RegionCoordinate>();
                    Regions.getRegionsInRadius(origin, (float)session.Distance, regionsInRange);
                    foreach (var regionCoord in regionsInRange)
                    {
                        var region = ItemManager.regions[regionCoord.x, regionCoord.y];
                        removed += region.items.Count(item => Vector3.Distance(item.point, origin) <= session.Distance);
                    }
                    ItemManager.ServerClearItemsInSphere(origin, (float)session.Distance);
                }
                else
                {
                    for (byte x = 0; x < Regions.WORLD_SIZE; x++)
                        for (byte y = 0; y < Regions.WORLD_SIZE; y++)
                            removed += ItemManager.regions[x, y].items.Count;
                    ItemManager.askClearAllItems();
                }
                await Context.Actor.PrintHintAsync(m_StringLocalizer["CLEARED_ITEMS", removed]);
            }

            if (session.ClearEmptyVehicles)
            {
                int removed = 0;
                foreach (var vehicle in VehicleManager.vehicles.ToList())
                {
                    if (vehicle == null || vehicle.asset == null) continue;
                    if (vehicle.passengers.All(p => p?.player == null) && (session.Distance == -1 || Vector3.Distance(vehicle.transform.position, origin) <= session.Distance) && vehicle.asset.id != 186 && vehicle.asset.id != 187)
                    {
                        VehicleManager.askVehicleDestroy(vehicle);
                        removed++;
                    }
                }
                await Context.Actor.PrintHintAsync(m_StringLocalizer["CLEARED_EMPTY_VEHICLES", removed]);
            }

            if (session.ClearZombies)
            {
                int removed = 0;
                foreach (var zombie in ZombieManager.regions.SelectMany(r => r.zombies).ToList())
                {
                    if (zombie != null && (session.Distance == -1 || Vector3.Distance(zombie.transform.position, origin) <= session.Distance))
                    {
                        zombie.tellDead(Vector3.zero, ERagdollEffect.NONE);
                        removed++;
                    }
                }
                await Context.Actor.PrintHintAsync(m_StringLocalizer["CLEARED_ZOMBIES", removed]);
            }

            if (session.ClearBarricades)
            {
                int removed = 0;
                var drops = new List<BarricadeDrop>();
                for (byte x = 0; x < Regions.WORLD_SIZE; x++)
                    for (byte y = 0; y < Regions.WORLD_SIZE; y++)
                        drops.AddRange(BarricadeManager.regions[x, y].drops);
                foreach (var vr in BarricadeManager.vehicleRegions)
                    drops.AddRange(vr.drops);

                foreach (var drop in drops)
                {
                    if (drop?.model != null && Vector3.Distance(drop.model.position, origin) <= session.Distance)
                    {
                        if (BarricadeManager.tryGetRegion(drop.model, out byte x, out byte y, out ushort plant, out _))
                        {
                            BarricadeManager.destroyBarricade(drop, x, y, plant);
                            removed++;
                        }
                    }
                }
                await Context.Actor.PrintHintAsync(m_StringLocalizer["CLEARED_BARRICADES", removed]);
            }

            if (session.ClearStructures)
            {
                int removed = 0;
                var drops = new List<StructureDrop>();
                for (byte x = 0; x < Regions.WORLD_SIZE; x++)
                    for (byte y = 0; y < Regions.WORLD_SIZE; y++)
                        drops.AddRange(StructureManager.regions[x, y].drops);

                foreach (var drop in drops)
                {
                    if (drop?.model != null && Vector3.Distance(drop.model.position, origin) <= session.Distance)
                    {
                        if (StructureManager.tryGetRegion(drop.model, out byte x, out byte y, out _))
                        {
                            StructureManager.destroyStructure(drop, x, y, Vector3.zero);
                            removed++;
                        }
                    }
                }
                await Context.Actor.PrintHintAsync(m_StringLocalizer["CLEARED_STRUCTURES", removed]);
            }
        }
    }
}



