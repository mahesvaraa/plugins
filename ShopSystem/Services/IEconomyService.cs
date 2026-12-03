using System.Threading.Tasks;
using OpenMod.API.Ioc;

namespace ShopSystem.Services
{
    [Service]
    public interface IEconomyService
    {
        Task<decimal> GetBalanceAsync(string steamId);
        Task<bool> UpdateBalanceAsync(string steamId, decimal amount); // amount can be negative
        Task<bool> TransferAsync(string fromSteamId, string toSteamId, decimal amount);
    }
}
