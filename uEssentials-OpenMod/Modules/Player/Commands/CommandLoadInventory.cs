using UEssentialsOpenMod.Extensions;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Localization;
using OpenMod.API.Commands;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using SDG.Unturned;
using UEssentialsOpenMod.Modules.Kit.Models;
using UEssentialsOpenMod.Services;
using OpenMod.Core.Permissions;
using Microsoft.Extensions.Logging;

namespace UEssentialsOpenMod.Modules.Player.Commands
{
    [Command("load")]
    [CommandDescription("Loads a previously saved inventory slot.")]
    [CommandSyntax("<slot>")]
    [RegisterCommandPermission("uessentials.load")]
    public class CommandLoadInventory : UnturnedCommand
    {
        private readonly IInventorySaveService m_InventorySaveService;
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;
        private readonly ILogger<CommandLoadInventory> m_Logger;

        public CommandLoadInventory(
            IInventorySaveService inventorySaveService,
            IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer,
            ILogger<CommandLoadInventory> logger,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_InventorySaveService = inventorySaveService;
            m_StringLocalizer = stringLocalizer;
            m_Logger = logger;
        }

        protected override async UniTask OnExecuteAsync()
        {
            if (Context.Parameters.Count != 1)
            {
                throw new CommandWrongUsageException(Context);
            }

            if (Context.Actor is not UnturnedUser player)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["CONSOLE_CANNOT_EXECUTE"]);
                return;
            }

            string slot = Context.Parameters[0];
            var items = await m_InventorySaveService.LoadInventoryAsync(player.Id, slot);

            if (items == null || items.Count == 0)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["INVENTORY_NOT_FOUND", slot]);
                return;
            }

            await UniTask.SwitchToMainThread();

            foreach (var item in items)
            {
                if (item == null) continue;
                try
                {
                    await item.GiveItem(player);
                }
                catch (Exception ex)
                {
                    m_Logger.LogError(ex, $"Failed to give saved inventory item to {player.DisplayName}");
                }
            }

            await Context.Actor.PrintHintAsync(m_StringLocalizer["INVENTORY_LOADED", slot]);
        }
    }
}
