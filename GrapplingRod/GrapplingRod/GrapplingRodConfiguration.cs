using System.Collections.Generic;

namespace GrapplingRod
{
    public class GrapplingRodConfiguration
    {
        public float LaunchSpeed { get; set; } = 50.0f;
        public float UpwardImpulse { get; set; } = 10.0f;
        public float BobberMass { get; set; } = 0.5f;
        public float ExtraBobberForce { get; set; } = 1000.0f;
        public List<ushort> AllowedItemIds { get; set; } = new List<ushort> { 503 };
        public List<string> AllowedItemNames { get; set; } = new List<string> { "Grappling" };
    }
}
