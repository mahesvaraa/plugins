using System;
using System.Threading.Tasks;
using ShopSystem.Database;
using ShopSystem.Database.Models;
using Microsoft.Extensions.Configuration;
using OpenMod.Unturned.Users;
using Steamworks;

namespace ShopSystem.Services
{
    public class PlayerService : IPlayerService
    {
        private readonly IDatabaseProvider m_DatabaseProvider;
        private readonly IConfiguration m_Configuration;
        private readonly IUnturnedUserDirectory m_UnturnedUserDirectory;

        public PlayerService(
            IDatabaseProvider databaseProvider, 
            IConfiguration configuration,
            IUnturnedUserDirectory unturnedUserDirectory)
        {
            m_DatabaseProvider = databaseProvider;
            m_Configuration = configuration;
            m_UnturnedUserDirectory = unturnedUserDirectory;
        }

        public UnturnedUser? GetOnlinePlayer(string steamId)
        {
            if (ulong.TryParse(steamId, out var id))
            {
                return m_UnturnedUserDirectory.FindUser(new CSteamID(id));
            }
            return null;
        }

        public Task<DbPlayer> GetOrCreatePlayerAsync(string steamId, string name)
        {
            var player = m_DatabaseProvider.Players.FindById(steamId);
            if (player == null)
            {
                var defaultBalance = m_Configuration.GetValue<decimal>("Economy:DefaultBalance", 100m);
                player = new DbPlayer
                {
                    Id = steamId,
                    Name = name,
                    Balance = defaultBalance,
                    FirstLogin = DateTime.UtcNow,
                    LastLogin = DateTime.UtcNow
                };
                m_DatabaseProvider.Players.Insert(player);
            }
            else
            {
                player.Name = name;
                player.LastLogin = DateTime.UtcNow;
                m_DatabaseProvider.Players.Update(player);
            }
            
            return Task.FromResult(player);
        }

        public Task UpdatePlayerAsync(DbPlayer player)
        {
            m_DatabaseProvider.Players.Update(player);
            return Task.CompletedTask;
        }
    }
}
