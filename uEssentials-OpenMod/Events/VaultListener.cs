using System.Threading.Tasks;
using OpenMod.API.Eventing;
using OpenMod.Unturned.Players;
using OpenMod.Unturned.Players.Inventory.Events;
using SDG.Unturned;
using UEssentialsOpenMod.Services;

namespace UEssentialsOpenMod.Events
{
    public class VaultListener : 
        IEventListener<UnturnedPlayerClosedStorageEvent>,
        IEventListener<UnturnedPlayerOpenedStorageEvent>,
        IEventListener<UnturnedPlayerItemAddedEvent>,
        IEventListener<UnturnedPlayerItemRemovedEvent>,
        IEventListener<UnturnedPlayerItemUpdatedEvent>
    {
        private readonly IVaultService m_VaultService;

        public VaultListener(IVaultService vaultService)
        {
            m_VaultService = vaultService;
        }

        public async Task HandleEventAsync(object? sender, UnturnedPlayerClosedStorageEvent @event)
        {
            await SaveIfVaultOpen(@event.Player, @event.Player.Player.inventory);
            
            var playerId = @event.Player.SteamId.ToString();
            if (m_VaultService.IsVaultOpen(playerId))
            {
                m_VaultService.SetVaultOpen(playerId, null);
                // Always clear virtual storage page when closing
                // Real storages will update this page when opened again
                @event.Player.Player.inventory.items[PlayerInventory.STORAGE].clear();
            }
        }

        public Task HandleEventAsync(object? sender, UnturnedPlayerOpenedStorageEvent @event)
        {
            var playerId = @event.Player.SteamId.ToString();
            // If a real storage is opened, the vault is no longer the active storage in page 7
            if (m_VaultService.IsVaultOpen(playerId))
            {
                m_VaultService.SetVaultOpen(playerId, null);
            }
            return Task.CompletedTask;
        }

        public async Task HandleEventAsync(object? sender, UnturnedPlayerItemAddedEvent @event)
        {
            if (@event.Page == PlayerInventory.STORAGE)
            {
                await SaveIfVaultOpen(@event.Player, @event.Player.Player.inventory);
            }
        }

        public async Task HandleEventAsync(object? sender, UnturnedPlayerItemRemovedEvent @event)
        {
            if (@event.Page == PlayerInventory.STORAGE)
            {
                await SaveIfVaultOpen(@event.Player, @event.Player.Player.inventory);
            }
        }

        public async Task HandleEventAsync(object? sender, UnturnedPlayerItemUpdatedEvent @event)
        {
            if (@event.Page == PlayerInventory.STORAGE)
            {
                await SaveIfVaultOpen(@event.Player, @event.Player.Player.inventory);
            }
        }

        private async Task SaveIfVaultOpen(UnturnedPlayer player, PlayerInventory inventory)
        {
            var playerId = player.SteamId.ToString();

            // If a physical storage is open, this is not the vault
            if (inventory.storage != null)
            {
                if (m_VaultService.IsVaultOpen(playerId))
                {
                    m_VaultService.SetVaultOpen(playerId, null);
                }
                return;
            }

            if (m_VaultService.IsVaultOpen(playerId))
            {
                var vaultItems = inventory.items[PlayerInventory.STORAGE];
                if (vaultItems != null)
                {
                    await m_VaultService.SaveVaultAsync(playerId, vaultItems);
                }
            }
        }
    }
}
