using EzVaults.Enums;
using System.Collections.Generic;

namespace EzVaults
{
    public class EzVaultsConfig
    {
        public bool CloseVaultOnPickup { get; set; }
        public bool CancelPickup { get; set; }
        public bool PickupActivateEvents { get; set; }
        public bool ManualHandler { get; set; }
        public bool SeperateVaults { get; set; }
        public bool ignoreCase { get; set; }
        public int AllowVehicle { get; set; }
        public float CacheTime { get; set; }
        public EDatabase Database { get; set; }
        public UnityEngine.Color Color { get; set; }
        public List<Vaulter> Vaulter { get; set; }

        public void LoadDefaults()
        {
            CloseVaultOnPickup = true;
            CancelPickup = false;
            PickupActivateEvents = true;
            ManualHandler = false;
            SeperateVaults = true;
            ignoreCase = true;
            AllowVehicle = 0;
            CacheTime = 0f;
            Database = EDatabase.FILE;
            Color = UnityEngine.Color.red;
            Vaulter = new List<Vaulter>() { 
                new Vaulter("Large", "Vault.Large", 10, 10), 
                new Vaulter("Small", "Vault.Small", 5, 5) 
            };
        }
    }
}
