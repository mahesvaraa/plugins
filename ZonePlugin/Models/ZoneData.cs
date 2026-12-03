using UnityEngine;

namespace ZonePlugin.Models
{
    public class ZoneData
    {
        public Vector3 Position { get; set; }
        public float Radius { get; set; }
        public ushort EffectId { get; set; }
        public DateTime CreatedAt { get; set; }

        public bool IsInside(Vector3 point)
        {
            return Vector3.Distance(Position, point) <= Radius;
        }
    }
}
