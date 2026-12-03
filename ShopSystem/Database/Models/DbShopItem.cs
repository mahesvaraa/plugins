using LiteDB;

namespace ShopSystem.Database.Models
{
    public class DbShopItem
    {
        [BsonId]
        public ushort ItemId { get; set; }
        
        public string Name { get; set; } = string.Empty;
        
        public decimal BuyPrice { get; set; }
        
        public decimal SellPrice { get; set; }
    }
}
