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
using OpenMod.UnityEngine.Extensions;
using SDG.Unturned;

using Cysharp.Threading.Tasks;

namespace UEssentialsOpenMod.Commands
{
    [Command("sort")]
    [CommandDescription("Sorts your inventory")]
    public class CommandSort : UnturnedCommand
    {
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;

        public CommandSort(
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

            var inventory = unturnedPlayer.Player.inventory;

            await UniTask.SwitchToMainThread();

            // We sort pages from 0 to 6 (Primary, Secondary, Apparel, Backpack, etc.)
            for (byte page = 0; page < PlayerInventory.PAGES - 2; page++)
            {
                var items = inventory.items[page];
                if (items == null || items.getItemCount() == 0) continue;

                var jarList = new List<ItemJar>();
                for (byte i = 0; i < items.getItemCount(); i++)
                {
                    jarList.Add(items.getItem(i));
                }

                // Sort by ID then quality then amount
                var sortedJars = jarList.OrderBy(j => j.item.id)
                                        .ThenByDescending(j => j.item.quality)
                                        .ThenByDescending(j => j.item.amount)
                                        .ToList();

                // Clear page
                while (items.getItemCount() > 0)
                {
                    items.removeItem(0);
                }

                // Try to add back
                foreach (var jar in sortedJars)
                {
                    // Reset rotation to 0 for better fit during auto-sort
                    if (!items.tryAddItem(jar.item))
                    {
                        // If it doesn't fit, drop it or keep trying other rotations?
                        // For now, just drop if it doesn't fit (shouldn't happen since we just took them out)
                        ItemManager.dropItem(jar.item, unturnedPlayer.Player.transform.position, false, true, true);
                    }
                }
            }

            await UniTask.SwitchToThreadPool();
            await unturnedPlayer.PrintHintAsync(m_StringLocalizer["sort:success"]);
        }
    }
}
