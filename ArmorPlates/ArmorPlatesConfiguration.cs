using System;

namespace ArmorPlates
{
    public class ArmorPlatesConfiguration
    {
        public ushort PlateItemId { get; set; } = 67;
        public int ArmorPerPlate { get; set; } = 20;
        public int MaxArmor { get; set; } = 100;
        public bool InfiniteStamina { get; set; } = true;
        public string ReplenishKey { get; set; } = "Reload";
        public double ReplenishCooldown { get; set; } = 1.0;
        public double SyncInterval { get; set; } = 0.1;
        public bool UseOxygenForArmor { get; set; } = true;
        public ushort ArmorUIEffectId { get; set; } = 0;
        public ushort ArmorHitEffectId { get; set; } = 0;
        public ushort ArmorBreakEffectId { get; set; } = 0;
        public ushort ReplenishEffectId { get; set; } = 0;
    }
}
