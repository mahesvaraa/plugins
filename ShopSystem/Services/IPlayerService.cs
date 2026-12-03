using System.Threading.Tasks;
using OpenMod.API.Ioc;
using ShopSystem.Database.Models;
using OpenMod.Unturned.Users;

namespace ShopSystem.Services
{
    [Service]
    public interface IPlayerService
    {
        Task<DbPlayer> GetOrCreatePlayerAsync(string steamId, string name);
        Task UpdatePlayerAsync(DbPlayer player);
        UnturnedUser? GetOnlinePlayer(string steamId);
    }
}
