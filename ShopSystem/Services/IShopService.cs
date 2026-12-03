using System.Collections.Generic;
using System.Threading.Tasks;
using OpenMod.API.Ioc;
using ShopSystem.Database.Models;

namespace ShopSystem.Services
{
    [Service]
    public interface IShopService
    {
        Task<DbShopItem?> GetItemAsync(ushort itemId);
        Task<DbShopVehicle?> GetVehicleAsync(ushort vehicleId);
        Task<List<DbShopItem>> GetAllItemsAsync();
        Task<List<DbShopVehicle>> GetAllVehiclesAsync();
        Task AddOrUpdateItemAsync(ushort itemId, string name, decimal buyPrice, decimal sellPrice);
        Task AddOrUpdateVehicleAsync(ushort vehicleId, string name, decimal price);
        Task RemoveItemAsync(ushort itemId);
        Task RemoveVehicleAsync(ushort vehicleId);
    }
}
