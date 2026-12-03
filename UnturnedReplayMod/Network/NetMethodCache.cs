using System;
using System.Reflection;
using SDG.NetPak;
using SDG.NetTransport;
using SDG.Unturned;
using UnityEngine;

namespace UnturnedReplay.Network
{
    /// <summary>
    /// Static cache for unturned RPC NetMethods and reflection handles.
    /// Initialized once, avoids repeated reflection lookups.
    /// </summary>
    public static class NetMethodCache
    {
        private static readonly FieldInfo? s_PlayerManagerSeqField =
            typeof(PlayerManager).GetField("seq", BindingFlags.Static | BindingFlags.NonPublic);

        public static readonly ClientStaticMethod SendPlayerStates =
            ClientStaticMethod.Get(PlayerManager.ReceivePlayerStates);

        // Stance (BaseNetId + 15)
        public static readonly ClientInstanceMethod<EPlayerStance> SendStance =
            ClientInstanceMethod<EPlayerStance>.Get(typeof(PlayerStance), nameof(PlayerStance.ReceiveStance));

        // Animator: Lean & Gesture (BaseNetId + 3)
        public static readonly ClientInstanceMethod<byte> SendLean =
            ClientInstanceMethod<byte>.Get(typeof(PlayerAnimator), nameof(PlayerAnimator.ReceiveLean));

        public static readonly ClientInstanceMethod<EPlayerGesture> SendGesture =
            ClientInstanceMethod<EPlayerGesture>.Get(typeof(PlayerAnimator), nameof(PlayerAnimator.ReceiveGesture));

        // Clothing (BaseNetId + 4)
        public static readonly ClientInstanceMethod SendClothingState =
            ClientInstanceMethod.Get(typeof(PlayerClothing), nameof(PlayerClothing.ReceiveClothingState));

        public static readonly ClientInstanceMethod<Guid, byte, byte[], bool> SendWearShirt =
            ClientInstanceMethod<Guid, byte, byte[], bool>.Get(typeof(PlayerClothing), nameof(PlayerClothing.ReceiveWearShirt));

        public static readonly ClientInstanceMethod<Guid, byte, byte[], bool> SendWearPants =
            ClientInstanceMethod<Guid, byte, byte[], bool>.Get(typeof(PlayerClothing), nameof(PlayerClothing.ReceiveWearPants));

        public static readonly ClientInstanceMethod<Guid, byte, byte[], bool> SendWearHat =
            ClientInstanceMethod<Guid, byte, byte[], bool>.Get(typeof(PlayerClothing), nameof(PlayerClothing.ReceiveWearHat));

        public static readonly ClientInstanceMethod<Guid, byte, byte[], bool> SendWearBackpack =
            ClientInstanceMethod<Guid, byte, byte[], bool>.Get(typeof(PlayerClothing), nameof(PlayerClothing.ReceiveWearBackpack));

        public static readonly ClientInstanceMethod<Guid, byte, byte[], bool> SendWearVest =
            ClientInstanceMethod<Guid, byte, byte[], bool>.Get(typeof(PlayerClothing), nameof(PlayerClothing.ReceiveWearVest));

        public static readonly ClientInstanceMethod<Guid, byte, byte[], bool> SendWearMask =
            ClientInstanceMethod<Guid, byte, byte[], bool>.Get(typeof(PlayerClothing), nameof(PlayerClothing.ReceiveWearMask));

        public static readonly ClientInstanceMethod<Guid, byte, byte[], bool> SendWearGlasses =
            ClientInstanceMethod<Guid, byte, byte[], bool>.Get(typeof(PlayerClothing), nameof(PlayerClothing.ReceiveWearGlasses));

        // Equipment (BaseNetId + 6)
        public static readonly ClientInstanceMethod<byte, byte, byte, Guid, byte, byte[], NetId> SendEquip =
            ClientInstanceMethod<byte, byte, byte, Guid, byte, byte[], NetId>.Get(typeof(PlayerEquipment), nameof(PlayerEquipment.ReceiveEquip));

        // Weapons and shooting (Target NetId = ghost.ActiveUseableNetId)
        public static readonly ClientInstanceMethod SendPlayShoot =
            ClientInstanceMethod.Get(typeof(UseableGun), nameof(UseableGun.ReceivePlayShoot));

        public static readonly ClientInstanceMethod<Vector3, Vector3, ushort, ushort> SendPlayProject =
            ClientInstanceMethod<Vector3, Vector3, ushort, ushort>.Get(typeof(UseableGun), nameof(UseableGun.ReceivePlayProject));

        public static readonly ClientInstanceMethod<bool> SendPlayReload =
            ClientInstanceMethod<bool>.Get(typeof(UseableGun), nameof(UseableGun.ReceivePlayReload));

        public static readonly ClientInstanceMethod SendPlayAimStart =
            ClientInstanceMethod.Get(typeof(UseableGun), nameof(UseableGun.ReceivePlayAimStart));

        public static readonly ClientInstanceMethod SendPlayAimStop =
            ClientInstanceMethod.Get(typeof(UseableGun), nameof(UseableGun.ReceivePlayAimStop));

        // Life: Death, Revive, Damage (BaseNetId + 10)
        public static readonly ClientInstanceMethod<Vector3, ERagdollEffect> SendDead =
            ClientInstanceMethod<Vector3, ERagdollEffect>.Get(typeof(PlayerLife), nameof(PlayerLife.ReceiveDead));

        public static readonly ClientInstanceMethod<Vector3, byte> SendRevive =
            ClientInstanceMethod<Vector3, byte>.Get(typeof(PlayerLife), nameof(PlayerLife.ReceiveRevive));

        public static readonly ClientInstanceMethod<byte, Vector3> SendDamagedEvent =
            ClientInstanceMethod<byte, Vector3>.Get(typeof(PlayerLife), nameof(PlayerLife.ReceiveDamagedEvent));

        /// <summary>
        /// Atomically gets and increments PlayerManager.seq for SendPlayerStates packets.
        /// </summary>
        public static uint GetAndIncrementSeq()
        {
            if (s_PlayerManagerSeqField != null)
            {
                uint current = (uint)(s_PlayerManagerSeqField.GetValue(null) ?? 0u);
                uint next = current + 1u;
                s_PlayerManagerSeqField.SetValue(null, next);
                return next;
            }

            return 1u;
        }
    }
}
