using System;
using UnityEngine;

namespace PurchaseZones.Models
{
    public class PurchaseZone
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public PurchaseZonePosition Position { get; set; } = new();
        public float Radius { get; set; }
        public ushort ItemId { get; set; }
        public uint Cost { get; set; }
        public bool UseExperience { get; set; } = true;
        public ushort EffectId { get; set; } = 0;
    }

    public class PurchaseZonePosition
    {
        public float X { get; set; }
        public float Y { get; set; }
        public float Z { get; set; }

        public Vector3 ToVector3() => new Vector3(X, Y, Z);
    }
}
