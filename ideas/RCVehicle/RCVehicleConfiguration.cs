using System;

namespace RCVehicle
{
    [Serializable]
    public class RCVehicleConfiguration
    {
        public float MotorForce { get; set; } = 15f;
        public float SteerTorque { get; set; } = 5f;
        public float MaxSpeed { get; set; } = 25f;
        public float MaxControlDistance { get; set; } = 100f;
        public bool ConsumeFuel { get; set; } = true;
        public float FuelBurnRate { get; set; } = 1f;
    }
}
