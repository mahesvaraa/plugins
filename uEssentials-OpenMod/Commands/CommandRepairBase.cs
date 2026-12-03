#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Localization;
using OpenMod.Core.Commands;
using OpenMod.Core.Permissions;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Players;
using OpenMod.Unturned.Users;
using OpenMod.UnityEngine.Extensions;
using SDG.Unturned;
using Steamworks;
using UEssentialsOpenMod.Extensions;
using UnityEngine;
using Cysharp.Threading.Tasks;

namespace UEssentialsOpenMod.Commands
{
    [Command("repairbase")]
    [CommandDescription("Repairs all structures and barricades nearby using resources")]
    [RegisterCommandPermission("uessentials.repairbase.admin")]
    public class CommandRepairBase : UnturnedCommand
    {
        private readonly UEssentialsConfiguration m_Configuration;
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;

        public CommandRepairBase(
            IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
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

            var pos = unturnedPlayer.Transform.Position.ToUnityVector();

            await UniTask.SwitchToMainThread();

            var radius = m_Configuration.Base.RepairRadius;
            var repairItemId = m_Configuration.Base.RepairItemId;

            int repairedCount = 0;
            bool outOfResources = false;

            // Find damaged buildables in nearby regions
            var damaged = new List<(object drop, object asset, ushort currentHealth, ushort maxHealth, bool isStructure)>();

            bool isAdmin = await Context.Actor.HasPermissionAsync("uessentials.repairbase.admin");

            // Use Regions.getRegionsInRadius for more accurate scanning
            var regionsInRange = new List<RegionCoordinate>();
            Regions.getRegionsInRadius(pos, radius, regionsInRange);

            foreach (var regionCoord in regionsInRange)
            {
                int x = regionCoord.x;
                int y = regionCoord.y;

                // Structures
                foreach (var drop in StructureManager.regions[x, y].drops)
                {
                    var data = drop.GetServersideData();
                    if (Vector3.Distance(drop.model.position, pos) <= radius && data.structure.health < drop.asset.health)
                    {
                        // Check ownership
                        if (isAdmin || data.owner == 0 || data.owner == unturnedPlayer.SteamId.m_SteamID || (unturnedPlayer.Player.quests.groupID != CSteamID.Nil && data.group == (ulong)unturnedPlayer.Player.quests.groupID))
                        {
                            damaged.Add((drop, drop.asset, data.structure.health, drop.asset.health, true));
                        }
                    }
                }

                // Barricades
                foreach (var drop in BarricadeManager.regions[x, y].drops)
                {
                    var data = drop.GetServersideData();
                    if (Vector3.Distance(drop.model.position, pos) <= radius && data.barricade.health < drop.asset.health)
                    {
                        // Check ownership
                        if (isAdmin || data.owner == 0 || data.owner == unturnedPlayer.SteamId.m_SteamID || (unturnedPlayer.Player.quests.groupID != CSteamID.Nil && data.group == (ulong)unturnedPlayer.Player.quests.groupID))
                        {
                            damaged.Add((drop, drop.asset, data.barricade.health, drop.asset.health, false));
                        }
                    }
                }
            }

            if (damaged.Count == 0)
            {
                await UniTask.SwitchToThreadPool();
                await unturnedPlayer.PrintHintAsync(m_StringLocalizer["repairbase:no_damaged"]);
                return;
            }

            foreach (var item in damaged)
            {
                // Check if player has repair item (Admins don't need resources)
                InventorySearch? search = null;
                if (!isAdmin)
                {
                    search = unturnedPlayer.Player.inventory.has(repairItemId);
                    if (search == null)
                    {
                        outOfResources = true;
                        break;
                    }
                }

                // Repair
                if (item.isStructure)
                {
                    var drop = (StructureDrop)item.drop;
                    StructureManager.repair(drop.model, drop.asset.health, 1f, unturnedPlayer.SteamId);
                }
                else
                {
                    var drop = (BarricadeDrop)item.drop;
                    BarricadeManager.repair(drop.model, drop.asset.health, 1f, unturnedPlayer.SteamId);
                }

                // Consume resource if not admin
                if (!isAdmin && search != null)
                {
                    var searchIndex = unturnedPlayer.Player.inventory.getIndex(search.page, search.jar.x, search.jar.y);
                    unturnedPlayer.Player.inventory.removeItem(search.page, searchIndex);
                }
                
                repairedCount++;
            }

            await UniTask.SwitchToThreadPool();
            
            if (outOfResources)
            {
                var itemName = (Assets.find(EAssetType.ITEM, repairItemId) as ItemAsset)?.itemName ?? "resources";
                await unturnedPlayer.PrintHintAsync(m_StringLocalizer["repairbase:out_of_resources", new { ItemName = itemName }]);
            }

            if (repairedCount > 0 || !outOfResources)
            {
                await unturnedPlayer.PrintHintAsync(m_StringLocalizer["repairbase:success", new { Count = repairedCount }]);
            }
        }
    }
}
