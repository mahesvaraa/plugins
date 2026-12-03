using System.Collections.Generic;
using PurchaseZones.Models;

namespace PurchaseZones
{
    public class Configuration
    {
        public List<PurchaseZone> Zones { get; set; } = new List<PurchaseZone>();
        public float CheckIntervalSeconds { get; set; } = 1.0f;
    }
}
