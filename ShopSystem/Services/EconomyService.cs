using System;
using System.Threading.Tasks;
using ShopSystem.Database;

namespace ShopSystem.Services
{
    public class EconomyService : IEconomyService
    {
        private readonly IDatabaseProvider m_DatabaseProvider;
        private readonly IPlayerService m_PlayerService;

        public EconomyService(IDatabaseProvider databaseProvider, IPlayerService playerService)
        {
            m_DatabaseProvider = databaseProvider;
            m_PlayerService = playerService;
        }

        public Task<decimal> GetBalanceAsync(string steamId)
        {
            var player = m_DatabaseProvider.Players.FindById(steamId);
            return Task.FromResult(player?.Balance ?? 0m);
        }

        public Task<bool> UpdateBalanceAsync(string steamId, decimal amount)
        {
            var player = m_DatabaseProvider.Players.FindById(steamId);
            
            if (player == null) return Task.FromResult(false);
            
            if (player.Balance + amount < 0) return Task.FromResult(false);
            
            player.Balance += amount;
            m_DatabaseProvider.Players.Update(player);
            return Task.FromResult(true);
        }

        public Task<bool> TransferAsync(string fromSteamId, string toSteamId, decimal amount)
        {
            if (amount <= 0) return Task.FromResult(false);
            
            var fromPlayer = m_DatabaseProvider.Players.FindById(fromSteamId);
            var toPlayer = m_DatabaseProvider.Players.FindById(toSteamId);
            
            if (fromPlayer == null || toPlayer == null) return Task.FromResult(false);
            if (fromPlayer.Balance < amount) return Task.FromResult(false);
            
            fromPlayer.Balance -= amount;
            toPlayer.Balance += amount;
            
            m_DatabaseProvider.Players.Update(fromPlayer);
            m_DatabaseProvider.Players.Update(toPlayer);
            
            return Task.FromResult(true);
        }
    }
}
