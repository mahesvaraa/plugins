using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ShopSystem.Database;
using ShopSystem.Database.Models;

namespace ShopSystem.Services
{
    public class ShopService : IShopService
    {
        private readonly IDatabaseProvider m_DatabaseProvider;

        public ShopService(IDatabaseProvider databaseProvider)
        {
            m_DatabaseProvider = databaseProvider;
        }

        public Task<DbShopItem?> GetItemAsync(ushort itemId)
        {
            var item = m_DatabaseProvider.ShopItems.FindById((int)itemId);
            return Task.FromResult<DbShopItem?>(item);
        }

        public Task<DbShopVehicle?> GetVehicleAsync(ushort vehicleId)
        {
            var vehicle = m_DatabaseProvider.ShopVehicles.FindById((int)vehicleId);
            return Task.FromResult<DbShopVehicle?>(vehicle);
        }

        public Task<List<DbShopItem>> GetAllItemsAsync()
        {
            var items = m_DatabaseProvider.ShopItems.FindAll().ToList();
            return Task.FromResult(items);
        }

        public Task<List<DbShopVehicle>> GetAllVehiclesAsync()
        {
            var vehicles = m_DatabaseProvider.ShopVehicles.FindAll().ToList();
            return Task.FromResult(vehicles);
        }

        public Task AddOrUpdateItemAsync(ushort itemId, string name, decimal buyPrice, decimal sellPrice)
        {
            var item = m_DatabaseProvider.ShopItems.FindById((int)itemId);
            if (item == null)
            {
                item = new DbShopItem { ItemId = itemId, Name = name, BuyPrice = buyPrice, SellPrice = sellPrice };
                m_DatabaseProvider.ShopItems.Insert(item);
            }
            else
            {
                item.Name = name;
                item.BuyPrice = buyPrice;
                item.SellPrice = sellPrice;
                m_DatabaseProvider.ShopItems.Update(item);
            }
            return Task.CompletedTask;
        }

        public Task AddOrUpdateVehicleAsync(ushort vehicleId, string name, decimal price)
        {
            var vehicle = m_DatabaseProvider.ShopVehicles.FindById((int)vehicleId);
            if (vehicle == null)
            {
                vehicle = new DbShopVehicle { VehicleId = vehicleId, Name = name, Price = price };
                m_DatabaseProvider.ShopVehicles.Insert(vehicle);
            }
            else
            {
                vehicle.Name = name;
                vehicle.Price = price;
                m_DatabaseProvider.ShopVehicles.Update(vehicle);
            }
            return Task.CompletedTask;
        }

        public Task RemoveItemAsync(ushort itemId)
        {
            m_DatabaseProvider.ShopItems.Delete((int)itemId);
            return Task.CompletedTask;
        }

        public Task RemoveVehicleAsync(ushort vehicleId)
        {
            m_DatabaseProvider.ShopVehicles.Delete((int)vehicleId);
            return Task.CompletedTask;
        }
    }
}
