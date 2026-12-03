#nullable enable
using UEssentialsOpenMod.Extensions;
using System.Linq;
using Cysharp.Threading.Tasks;
using OpenMod.API.Commands;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using SDG.Unturned;
using System;
using Microsoft.Extensions.Localization;
using OpenMod.Core.Permissions;

namespace UEssentialsOpenMod.Modules.World.Commands
{
    [Command("respawnitems")]
    [CommandAlias("ritems")]
    [CommandDescription("Respawn all items on the map.")]
    [RegisterCommandPermission("uessentials.respawnitems")]
    public class CommandRespawnItems : UnturnedCommand
    {
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;

        public CommandRespawnItems(
            IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_StringLocalizer = stringLocalizer;
        }

        protected override async UniTask OnExecuteAsync()
        {
            await CheckPermissionAsync("uessentials.respawnitems");

            await UniTask.SwitchToMainThread();

            int count = ItemManager.regions.Cast<ItemRegion>().Sum(r => r.items.Count);
            
            for (byte x = 0; x < Regions.WORLD_SIZE; x++)
            {
                for (byte y = 0; y < Regions.WORLD_SIZE; y++)
                {
                    ItemManager.askClearRegionItems(x, y);
                    ItemManager.instance.generateItems(x, y);
                }
            }

            await Context.Actor.PrintHintAsync(m_StringLocalizer["RESPAWNED_ITEMS", count]);
        }
    }
}


