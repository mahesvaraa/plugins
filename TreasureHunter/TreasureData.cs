using System;
using System.Collections.Generic;
using UnityEngine;

namespace TreasureHunter
{
    [Serializable]
    public class TreasurePoint
    {
        public string Id;
        public float X;
        public float Y;
        public float Z;
        public int Hits;

        public TreasurePoint()
        {
            Id = Guid.NewGuid().ToString();
        }

        public Vector3 Position => new Vector3(X, Y, Z);

        public void SetPosition(Vector3 pos)
        {
            X = pos.x;
            Y = pos.y;
            Z = pos.z;
        }
    }

    [Serializable]
    public class TreasureData
    {
        public List<TreasurePoint> Treasures = new List<TreasurePoint>();
    }
}
