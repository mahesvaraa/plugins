using System;
using UnityEngine;

namespace RandomVaults
{
    [Serializable]
    public class VaultInfo
    {
        public float x;
        public float y;
        public float z;
        public float rotX;
        public float rotY;
        public float rotZ;
        public float rotW;
        public uint InstanceID;
        public ushort BarricadeID;

        public Vector3 Position => new Vector3(x, y, z);
        public Quaternion Rotation => new Quaternion(rotX, rotY, rotZ, rotW);

        public void SetPosition(Vector3 pos)
        {
            x = pos.x;
            y = pos.y;
            z = pos.z;
        }

        public void SetRotation(Quaternion rot)
        {
            rotX = rot.x;
            rotY = rot.y;
            rotZ = rot.z;
            rotW = rot.w;
        }
    }

    [Serializable]
    public class VaultData
    {
        public System.Collections.Generic.List<VaultInfo> Vaults = new System.Collections.Generic.List<VaultInfo>();
    }
}
