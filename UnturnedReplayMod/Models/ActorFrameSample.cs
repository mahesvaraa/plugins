using UnityEngine;

namespace UnturnedReplay.Models
{
    /// <summary>
    /// Value type storing high-frequency actor transform sample (20 Hz) with zero GC allocation.
    /// Uses 1-byte compressed pitch and yaw matching Unturned network protocol.
    /// </summary>
    public readonly struct ActorFrameSample
    {
        public readonly ushort ActorIndex; // Index into ReplayClip.Actors
        public readonly Vector3 Position;
        public readonly byte Pitch;        // 0..180, 90 = straight ahead (PlayerStateUpdate.angle)
        public readonly byte Yaw;          // 0..255 (MeasurementTool.angleToByte / PlayerStateUpdate.rot)

        public ActorFrameSample(ushort actorIndex, Vector3 position, byte pitch, byte yaw)
        {
            ActorIndex = actorIndex;
            Position = position;
            Pitch = pitch;
            Yaw = yaw;
        }
    }
}
