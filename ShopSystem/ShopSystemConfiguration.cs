using System;

namespace ShopSystem
{
    public class ShopSystemConfiguration
    {
        public EconomyConfig Economy { get; set; } = new();
        public StatsConfig Stats { get; set; } = new();
        public ShopConfig Shop { get; set; } = new();
        public VaultSellConfig VaultSell { get; set; } = new();
    }

    public class EconomyConfig
    {
        public decimal DefaultBalance { get; set; } = 100m;
        public string CurrencyName { get; set; } = "$";
        public string CurrencySymbol { get; set; } = "$";
    }

    public class StatsConfig
    {
        public int PointsPerKill { get; set; } = 10;
        public int PointsPerZombieKill { get; set; } = 1;
        public int PointsLostOnDeath { get; set; } = 5;
    }

    public class ShopConfig
    {
        public bool CanBuyVehicles { get; set; } = true;
        public decimal DefaultItemPrice { get; set; } = 50m;
        public decimal DefaultVehiclePrice { get; set; } = 500m;
    }

    public class VaultSellConfig
    {
        public int VaultWidth { get; set; } = 10;
        public int VaultHeight { get; set; } = 10;
        public decimal PriceMultiplier { get; set; } = 0.5m;
    }
}
