using System;
using SDG.Unturned;
using UnityEngine;

namespace UnturnedReplay.Models
{
    public enum ReplayEventType : byte
    {
        StanceChanged,
        LeanChanged,
        GesturePlayed,
        ClothingChanged,
        Equip,
        Dequip,
        GunShoot,
        GunProject,
        GunReload,
        GunAimStart,
        GunAimStop,
        ActorDamaged,
        ActorDied,
        ActorRevived,
        WorldEffect
    }

    public enum ClothingSlot : byte
    {
        Shirt = 0,
        Pants = 1,
        Hat = 2,
        Backpack = 3,
        Vest = 4,
        Mask = 5,
        Glasses = 6
    }

    /// <summary>
    /// Discrete event captured during gameplay (shots, animation changes, damage, death, equips).
    /// </summary>
    public sealed class ReplayEvent
    {
        public float Timestamp { get; set; }
        public ushort ActorIndex { get; set; }
        public ReplayEventType Type { get; set; }

        public byte ByteData { get; set; }
        public ushort ExtraData1 { get; set; }
        public ushort ExtraData2 { get; set; }
        public bool BoolData { get; set; }

        public Vector3 VectorData1 { get; set; }
        public Vector3 VectorData2 { get; set; }

        public Guid GuidData { get; set; }
        public byte Quality { get; set; } = 100;
        public byte[]? State { get; set; }

        // Convenient factory methods:
        public static ReplayEvent CreateStance(float time, ushort actorIndex, EPlayerStance stance) => new()
        {
            Timestamp = time,
            ActorIndex = actorIndex,
            Type = ReplayEventType.StanceChanged,
            ByteData = (byte)stance
        };

        public static ReplayEvent CreateLean(float time, ushort actorIndex, byte lean) => new()
        {
            Timestamp = time,
            ActorIndex = actorIndex,
            Type = ReplayEventType.LeanChanged,
            ByteData = lean
        };

        public static ReplayEvent CreateGesture(float time, ushort actorIndex, EPlayerGesture gesture) => new()
        {
            Timestamp = time,
            ActorIndex = actorIndex,
            Type = ReplayEventType.GesturePlayed,
            ByteData = (byte)gesture
        };

        public static ReplayEvent CreateClothing(float time, ushort actorIndex, ClothingSlot slot, Guid guid, byte quality, byte[]? state) => new()
        {
            Timestamp = time,
            ActorIndex = actorIndex,
            Type = ReplayEventType.ClothingChanged,
            ByteData = (byte)slot,
            GuidData = guid,
            Quality = quality,
            State = state
        };

        public static ReplayEvent CreateEquip(float time, ushort actorIndex, byte page, byte x, byte y, Guid guid, byte quality, byte[]? state) => new()
        {
            Timestamp = time,
            ActorIndex = actorIndex,
            Type = ReplayEventType.Equip,
            ByteData = page,
            ExtraData1 = x,
            ExtraData2 = y,
            GuidData = guid,
            Quality = quality,
            State = state
        };

        public static ReplayEvent CreateDequip(float time, ushort actorIndex) => new()
        {
            Timestamp = time,
            ActorIndex = actorIndex,
            Type = ReplayEventType.Dequip
        };

        public static ReplayEvent CreateGunShoot(float time, ushort actorIndex) => new()
        {
            Timestamp = time,
            ActorIndex = actorIndex,
            Type = ReplayEventType.GunShoot
        };

        public static ReplayEvent CreateGunProject(float time, ushort actorIndex, Vector3 origin, Vector3 direction, ushort barrelId, ushort magazineId) => new()
        {
            Timestamp = time,
            ActorIndex = actorIndex,
            Type = ReplayEventType.GunProject,
            VectorData1 = origin,
            VectorData2 = direction,
            ExtraData1 = barrelId,
            ExtraData2 = magazineId
        };

        public static ReplayEvent CreateGunReload(float time, ushort actorIndex, bool hammer) => new()
        {
            Timestamp = time,
            ActorIndex = actorIndex,
            Type = ReplayEventType.GunReload,
            BoolData = hammer
        };

        public static ReplayEvent CreateGunAim(float time, ushort actorIndex, bool isAiming) => new()
        {
            Timestamp = time,
            ActorIndex = actorIndex,
            Type = isAiming ? ReplayEventType.GunAimStart : ReplayEventType.GunAimStop
        };

        public static ReplayEvent CreateDamaged(float time, ushort actorIndex, byte damageAmount, Vector3 direction) => new()
        {
            Timestamp = time,
            ActorIndex = actorIndex,
            Type = ReplayEventType.ActorDamaged,
            ByteData = damageAmount,
            VectorData1 = direction
        };

        public static ReplayEvent CreateDied(float time, ushort actorIndex, Vector3 ragdollForce, ERagdollEffect effect) => new()
        {
            Timestamp = time,
            ActorIndex = actorIndex,
            Type = ReplayEventType.ActorDied,
            VectorData1 = ragdollForce,
            ByteData = (byte)effect
        };

        public static ReplayEvent CreateRevived(float time, ushort actorIndex, Vector3 pos, byte angle) => new()
        {
            Timestamp = time,
            ActorIndex = actorIndex,
            Type = ReplayEventType.ActorRevived,
            VectorData1 = pos,
            ByteData = angle
        };

        public static ReplayEvent CreateWorldEffect(float time, Guid effectGuid, Vector3 position) => new()
        {
            Timestamp = time,
            Type = ReplayEventType.WorldEffect,
            GuidData = effectGuid,
            VectorData1 = position
        };
    }
}
