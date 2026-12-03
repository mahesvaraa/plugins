using Newtonsoft.Json;
using UEssentialsOpenMod.Json.Converters;
using System.Numerics;

namespace UEssentialsOpenMod.Modules.Warp.Models
{
    public class WarpData
    {
        public string Name { get; set; }
        public float Rotation { get; set; }

        [JsonConverter(typeof(Vector3JsonConverter))]
        public Vector3 Location { get; set; }

        public WarpData(string name, Vector3 location, float rotation)
        {
            Name = name;
            Location = location;
            Rotation = rotation;
        }
    }
}
