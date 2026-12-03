using System.Collections.Generic;
using UEssentialsOpenMod.Modules.Warp.Models;

namespace UEssentialsOpenMod.Modules.Warp.Configuration
{
    public class WarpConfiguration
    {
        public Dictionary<string, WarpData> Warps { get; set; } = new Dictionary<string, WarpData>();
        public int TeleportDelay { get; set; } = 0;
    }
}
