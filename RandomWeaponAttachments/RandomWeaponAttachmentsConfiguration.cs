using System;
using System.Collections.Generic;

namespace RandomWeaponAttachments
{
    public class WeaponConfig
    {
        public ushort Id { get; set; }
        public ushort[] Scopes { get; set; }
        public ushort[] Tacticals { get; set; }
        public ushort[] Grips { get; set; }
        public ushort[] Barrels { get; set; }
        public ushort[] Magazines { get; set; }
    }

    public class RandomWeaponAttachmentsConfiguration
    {
        public float GlobalAttachmentChance { get; set; } = 0.5f;
        public List<WeaponConfig> Weapons { get; set; } = new List<WeaponConfig>();
    }
}
