#nullable enable
using SDG.Unturned;
using UnityEngine;
using OpenMod.Unturned.Players;

namespace UEssentialsOpenMod.Modules.Vehicle.Components
{
    public class VehicleFeaturesComponent : MonoBehaviour
    {
        public bool AutoRefuel { get; set; }
        public bool AutoRepair { get; set; }
        
        private UnturnedPlayer? m_Player;
        private UEssentialsConfiguration? m_Config;

        public void Initialize(UnturnedPlayer player, UEssentialsConfiguration config)
        {
            m_Player = player;
            m_Config = config;
        }

        private void FixedUpdate()
        {
            if (m_Player == null || m_Config == null) return;

            var player = m_Player.Player;
            if (!player.look.IsControllingFreecam && !player.look.isTracking && player.movement.getVehicle() == null)
            {
                // Not in vehicle or orbit mode
                return;
            }

            var currentVeh = player.movement.getVehicle();
            if (currentVeh == null) return;

            if (AutoRefuel)
            {
                var needRefuelPercentage = (currentVeh.asset.fuel * m_Config.VehicleFeatures.RefuelPercentage) / 100f;
                if (currentVeh.fuel <= needRefuelPercentage)
                {
                    VehicleManager.sendVehicleFuel(currentVeh, currentVeh.asset.fuel);
                    currentVeh.fuel = currentVeh.asset.fuel;
                }
            }

            if (AutoRepair)
            {
                var needRepairPercentage = (currentVeh.asset.health * m_Config.VehicleFeatures.RepairPercentage) / 100f;
                if (currentVeh.health <= needRepairPercentage)
                {
                    VehicleManager.sendVehicleHealth(currentVeh, currentVeh.asset.health);
                    currentVeh.health = currentVeh.asset.health;
                }
            }
        }
    }
}
