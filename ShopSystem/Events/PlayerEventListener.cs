using System;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Localization;
using OpenMod.API.Eventing;
using OpenMod.Unturned.Players.Connections.Events;
using OpenMod.Unturned.Players.Inventory.Events;
using OpenMod.Unturned.Players.Life.Events;
using OpenMod.Unturned.Players.Stats.Events;
using ShopSystem.Services;
using SDG.Unturned;
using OpenMod.Unturned.Players;

using Steamworks;

namespace ShopSystem.Events
{
    public class PlayerEventListener : 
        IEventListener<UnturnedPlayerConnectedEvent>,
        IEventListener<UnturnedPlayerDisconnectedEvent>,
        IEventListener<UnturnedPlayerClosedStorageEvent>,
        IEventListener<UnturnedPlayerDeathEvent>,
        IEventListener<UnturnedPlayerStatIncrementedEvent>
    {
        private readonly IPlayerService m_PlayerService;
        private readonly IVaultSellService m_VaultSellService;
        private readonly IShopService m_ShopService;
        private readonly IEconomyService m_EconomyService;
        private readonly IConfiguration m_Configuration;
        private readonly IStringLocalizer m_StringLocalizer;

        public PlayerEventListener(
            IPlayerService playerService,
            IVaultSellService vaultSellService,
            IShopService shopService,
            IEconomyService economyService,
            IConfiguration configuration,
            IStringLocalizer stringLocalizer)
        {
            m_PlayerService = playerService;
            m_VaultSellService = vaultSellService;
            m_ShopService = shopService;
            m_EconomyService = economyService;
            m_Configuration = configuration;
            m_StringLocalizer = stringLocalizer;
        }

        public async Task HandleEventAsync(object? sender, UnturnedPlayerConnectedEvent @event)
        {
            await m_PlayerService.GetOrCreatePlayerAsync(@event.Player.SteamId.ToString(), @event.Player.SteamPlayer.playerID.characterName);
        }

        public async Task HandleEventAsync(object? sender, UnturnedPlayerDisconnectedEvent @event)
        {
            var steamId = @event.Player.SteamId.ToString();
            var player = await m_PlayerService.GetOrCreatePlayerAsync(steamId, @event.Player.SteamPlayer.playerID.characterName);
            
            var sessionMinutes = (int)(DateTime.UtcNow - player.LastLogin).TotalMinutes;
            if (sessionMinutes > 0)
            {
                player.Playtime += sessionMinutes;
                await m_PlayerService.UpdatePlayerAsync(player);
            }
        }

        public async Task HandleEventAsync(object? sender, UnturnedPlayerStatIncrementedEvent @event)
        {
            if (@event.Stat == EPlayerStat.KILLS_ZOMBIES_NORMAL || 
                @event.Stat == EPlayerStat.KILLS_ZOMBIES_MEGA)
            {
                var steamId = @event.Player.SteamId.ToString();
                var player = await m_PlayerService.GetOrCreatePlayerAsync(steamId, @event.Player.SteamPlayer.playerID.characterName);
                
                player.ZombieKills++;
                var pointsPerZombie = m_Configuration.GetValue<int>("Stats:PointsPerZombieKill", 1);
                player.Points += pointsPerZombie;
                
                await m_PlayerService.UpdatePlayerAsync(player);
            }
        }

        public async Task HandleEventAsync(object? sender, UnturnedPlayerClosedStorageEvent @event)
        {
            var steamId = @event.Player.SteamId.ToString();
            if (m_VaultSellService.IsVaultOpen(steamId))
            {
                var vaultItems = @event.Player.Player.inventory.items[PlayerInventory.STORAGE];
                decimal totalEarned = 0;
                var multiplier = m_Configuration.GetValue<decimal>("VaultSell:PriceMultiplier", 0.5m);

                for (byte i = 0; i < vaultItems.getItemCount(); i++)
                {
                    var jar = vaultItems.getItem(i);
                    var shopItem = await m_ShopService.GetItemAsync(jar.item.id);
                    
                    if (shopItem != null && shopItem.SellPrice > 0)
                    {
                        totalEarned += shopItem.SellPrice * multiplier;
                    }
                }

                vaultItems.clear();
                m_VaultSellService.SetVaultOpen(steamId, null);

                if (totalEarned > 0)
                {
                    await m_EconomyService.UpdateBalanceAsync(steamId, totalEarned);
                    var currency = m_Configuration.GetValue<string>("Economy:CurrencySymbol", "$");
                    await @event.Player.PrintMessageAsync(m_StringLocalizer["vault_sell:sold_all", totalEarned, currency]);
                }
                else
                {
                    await @event.Player.PrintMessageAsync(m_StringLocalizer["vault_sell:no_items"]);
                }
            }
        }

        public async Task HandleEventAsync(object? sender, UnturnedPlayerDeathEvent @event)
        {
            var victimId = @event.Player.SteamId.ToString();
            var victim = await m_PlayerService.GetOrCreatePlayerAsync(victimId, @event.Player.SteamPlayer.playerID.characterName);

            victim.Deaths++;
            var pointsLost = m_Configuration.GetValue<int>("Stats:PointsLostOnDeath", 5);
            victim.Points = Math.Max(0, victim.Points - pointsLost);

            // Handle Bounty
            if (victim.Bounty > 0)
            {
                var instigatorId = @event.Instigator.ToString();
                var killerPlayer = m_PlayerService.GetOnlinePlayer(instigatorId);

                if (killerPlayer != null && killerPlayer.SteamId != @event.Player.SteamId)
                {
                    await m_EconomyService.UpdateBalanceAsync(instigatorId, victim.Bounty);
                    
                    var currency = m_Configuration.GetValue<string>("Economy:CurrencySymbol", "$");
                    await killerPlayer.PrintMessageAsync(m_StringLocalizer["hitman:bounty_claimed", killerPlayer.DisplayName, victim.Bounty, currency, @event.Player.SteamPlayer.playerID.characterName]);
                    
                    victim.Bounty = 0;
                }
            }

            await m_PlayerService.UpdatePlayerAsync(victim);

            // Handle Killer Stats
            if (@event.Instigator != CSteamID.Nil && @event.Instigator != @event.Player.SteamId)
            {
                var killerId = @event.Instigator.ToString();
                var killerPlayer = m_PlayerService.GetOnlinePlayer(killerId);
                
                if (killerPlayer != null)
                {
                    var dbKiller = await m_PlayerService.GetOrCreatePlayerAsync(killerId, killerPlayer.DisplayName);
                    
                    dbKiller.Kills++;
                    dbKiller.Points += m_Configuration.GetValue<int>("Stats:PointsPerKill", 10);
                    
                    await m_PlayerService.UpdatePlayerAsync(dbKiller);
                }
            }
        }
    }
}
