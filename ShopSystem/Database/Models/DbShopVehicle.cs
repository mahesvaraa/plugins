using LiteDB;

namespace ShopSystem.Database.Models
{
    public class DbShopVehicle
    {
        [BsonId]
        public ushort VehicleId { get; set; }
        
        public string Name { get; set; } = string.Empty;
        
        public decimal Price { get; set; }
    }
}
