using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Extensions.Localization;
using OpenMod.Core.Commands;
using OpenMod.Core.Permissions;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Players;
using OpenMod.Unturned.Users;
using SDG.Unturned;
using UEssentialsOpenMod.Extensions;
using UnityEngine;
using Cysharp.Threading.Tasks;

namespace UEssentialsOpenMod.Commands
{
    [Command("drop")]
    [CommandDescription("Drops the item you are currently holding.")]
    [RegisterCommandPermission("uessentials.dump.admin")]
    public class CommandDrop : UnturnedCommand
    {
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;

        public CommandDrop(
            IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_StringLocalizer = stringLocalizer;
        }

        protected override async UniTask OnExecuteAsync()
        {
            var unturnedPlayer = (Context.Actor as UnturnedUser)?.Player ?? (Context.Actor as UnturnedPlayer);
            if (unturnedPlayer == null)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["common:player_only"]);
                return;
            }

            var player = unturnedPlayer.Player;

            await UniTask.SwitchToMainThread();

            if (player.equipment.asset == null)
            {
                await UniTask.SwitchToThreadPool();
                await unturnedPlayer.PrintHintAsync(m_StringLocalizer["drop:no_item"]);
                return;
            }

            byte page = player.equipment.equippedPage;
            byte x = player.equipment.equipped_x;
            byte y = player.equipment.equipped_y;
            byte index = player.inventory.getIndex(page, x, y);

            if (index == byte.MaxValue)
            {
                await UniTask.SwitchToThreadPool();
                await unturnedPlayer.PrintHintAsync(m_StringLocalizer["drop:not_found"]);
                return;
            }

            var jar = player.inventory.getItem(page, index);
            var item = jar.item;
            var asset = player.equipment.asset;
            
            // Try to find nearest storage to put item in
            InteractableStorage? nearestStorage = null;
            ItemBarricadeAsset? storageAsset = null;
            float minDist = float.MaxValue;
            var pos = player.transform.position;
            bool isAdmin = await Context.Actor.HasPermissionAsync("uessentials.dump.admin");

            var regionsInRange = new List<RegionCoordinate>();
            Regions.getRegionsInRadius(pos, 10f, regionsInRange);

            foreach (var regionCoord in regionsInRange)
            {
                foreach (var drop in BarricadeManager.regions[regionCoord.x, regionCoord.y].drops)
                {
                    if (drop.interactable is InteractableStorage storage)
                    {
                        float dist = Vector3.Distance(storage.transform.position, pos);
                        if (dist < minDist && dist <= 10f) // 10m radius
                        {
                            // Check ownership
                            if (isAdmin || storage.checkStore(player.channel.owner.playerID.steamID, player.quests.groupID))
                            {
                                minDist = dist;
                                nearestStorage = storage;
                                storageAsset = drop.asset;
                            }
                        }
                    }
                }
            }

            if (nearestStorage != null && nearestStorage.items.tryAddItem(item))
            {
                // Successfully added to storage
                player.equipment.dequip();
                player.inventory.removeItem(page, index);
                
                await UniTask.SwitchToThreadPool();
                var storageName = storageAsset?.itemName ?? "storage";
                await unturnedPlayer.PrintHintAsync(m_StringLocalizer["dump:success", new { Count = 1, Storage = storageName }]);
            }
            else
            {
                // Drop item at player position as fallback
                ItemManager.dropItem(item, player.transform.position, false, true, true);
                
                // Remove from equipment and inventory
                player.equipment.dequip();
                player.inventory.removeItem(page, index);
                
                await UniTask.SwitchToThreadPool();
                await unturnedPlayer.PrintHintAsync(m_StringLocalizer["drop:success", new { ItemName = asset.itemName }]);
            }
        }
    }
}
