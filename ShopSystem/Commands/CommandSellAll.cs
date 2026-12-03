using System;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Localization;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using ShopSystem.Services;
using Cysharp.Threading.Tasks;
using SDG.Unturned;

namespace ShopSystem.Commands
{
    [Command("sellall")]
    [CommandDescription("Open a virtual vault to sell multiple items at once")]
    public class CommandSellAll : UnturnedCommand
    {
        private readonly IVaultSellService m_VaultSellService;
        private readonly IConfiguration m_Configuration;
        private readonly IStringLocalizer m_StringLocalizer;

        public CommandSellAll(
            IVaultSellService vaultSellService,
            IConfiguration configuration,
            IStringLocalizer stringLocalizer,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_VaultSellService = vaultSellService;
            m_Configuration = configuration;
            m_StringLocalizer = stringLocalizer;
        }

        protected override async UniTask OnExecuteAsync()
        {
            if (Context.Actor is not UnturnedUser user)
            {
                await Context.Actor.PrintMessageAsync(m_StringLocalizer["common:player_only"]);
                return;
            }

            var steamId = user.SteamId.ToString();
            
            await UniTask.SwitchToMainThread();
            
            var width = (byte)m_Configuration.GetValue<int>("VaultSell:VaultWidth", 10);
            var height = (byte)m_Configuration.GetValue<int>("VaultSell:VaultHeight", 10);
            
            var items = new Items(PlayerInventory.STORAGE);
            items.resize(width, height);
            
            user.Player.Player.inventory.updateItems(PlayerInventory.STORAGE, items);
            user.Player.Player.inventory.sendStorage();
            
            // Открываем хранилище принудительно
            user.Player.Player.inventory.isStorageTrunk = false;
            user.Player.Player.inventory.storage = null; // Сбрасываем текущее хранилище
            user.Player.Player.inventory.updateItems(PlayerInventory.STORAGE, items);
            user.Player.Player.animator.sendGesture(EPlayerGesture.ARREST_START, true); // Используем доступный жест с параметром 'all'
            
            await UniTask.SwitchToThreadPool();
            
            m_VaultSellService.SetVaultOpen(steamId, items);
            await user.PrintMessageAsync(m_StringLocalizer["vault_sell:opened"]);
        }
    }
}
