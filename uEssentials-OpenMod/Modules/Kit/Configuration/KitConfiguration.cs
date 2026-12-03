#nullable enable
using OpenMod.API.Plugins;
using System.Collections.Generic;
using System.ComponentModel;

namespace UEssentialsOpenMod.Modules.Kit.Configuration
{
    public class KitConfiguration
    {
        [DefaultValue(0)]
        public uint GlobalCooldown { get; set; } = 0;

        public Dictionary<string, Models.Kit> Kits { get; set; } = new Dictionary<string, Models.Kit>();
    }
}