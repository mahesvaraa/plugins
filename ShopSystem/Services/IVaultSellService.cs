using System.Threading.Tasks;
using OpenMod.API.Ioc;
using SDG.Unturned;

namespace ShopSystem.Services
{
    [Service]
    public interface IVaultSellService
    {
        void SetVaultOpen(string steamId, Items? items);
        bool IsVaultOpen(string steamId);
        Items? GetOpenVault(string steamId);
    }
}
