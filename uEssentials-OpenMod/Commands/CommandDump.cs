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
using UEssentialsOpenMod.Extensions;
using UnityEngine;
using Cysharp.Threading.Tasks;

namespace UEssentialsOpenMod.Commands
{
    [Command("dump")]
    [CommandDescription("Moves items from your inventory to the nearest storage")]
    [RegisterCommandPermission("uessentials.dump.admin")]
    public class CommandDump : UnturnedCommand
    {
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;

        public CommandDump(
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

            var pos = unturnedPlayer.Transform.Position.ToUnityVector();

            await UniTask.SwitchToMainThread();

            // Find nearest storage in nearby regions
            InteractableStorage? nearestStorage = null;
            ItemBarricadeAsset? storageAsset = null;
            float minDist = float.MaxValue;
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
                            if (isAdmin || storage.checkStore(unturnedPlayer.Player.channel.owner.playerID.steamID, unturnedPlayer.Player.quests.groupID))
                            {
                                minDist = dist;
                                nearestStorage = storage;
                                storageAsset = drop.asset;
                            }
                        }
                    }
                }
            }

            if (nearestStorage == null)
            {
                await UniTask.SwitchToThreadPool();
                await unturnedPlayer.PrintHintAsync(m_StringLocalizer["dump:no_storage"]);
                return;
            }

            var inventory = unturnedPlayer.Player.inventory;
            int movedCount = 0;

            // Move items from all pages except Primary/Secondary and Apparel
            for (byte page = 2; page < PlayerInventory.PAGES - 2; page++)
            {
                var items = inventory.items[page];
                if (items == null) continue;

                for (int i = items.getItemCount() - 1; i >= 0; i--) // Iterate backwards to remove
                {
                    var jar = items.getItem((byte)i);
                    if (nearestStorage.items.tryAddItem(jar.item))
                    {
                        items.removeItem((byte)i);
                        movedCount++;
                    }
                }
            }

            await UniTask.SwitchToThreadPool();

            if (movedCount > 0)
            {
                await unturnedPlayer.PrintHintAsync(m_StringLocalizer["dump:success", new { Count = movedCount, Storage = storageAsset?.itemName ?? "storage" }]);
            }
            else
            {
                await unturnedPlayer.PrintHintAsync(m_StringLocalizer["dump:failed"]);
            }
        }
    }
}
