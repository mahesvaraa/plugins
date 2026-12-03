using System.Collections.Generic;

namespace SkinChanger.Models
{
    public class PlayerSkinData
    {
        // ItemID -> SkinItemDefID
        public Dictionary<ushort, int> Skins { get; set; } = new Dictionary<ushort, int>();
    }
}
