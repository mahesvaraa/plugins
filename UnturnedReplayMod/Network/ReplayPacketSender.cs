using System;
using System.Collections.Generic;
using SDG.NetPak;
using SDG.NetTransport;
using SDG.Unturned;
using UnturnedReplay.Models;
using UnityEngine;

namespace UnturnedReplay.Network
{
    /// <summary>
    /// Handles all low-level packet dispatching targeted at a specific viewer transport connection.
    /// Never creates game objects on the server; sends raw network packets so the viewer client
    /// instantiates and controls ghost player models locally.
    /// </summary>
    public static class ReplayPacketSender
    {
        /// <summary>
        /// Sends EClientMessage.PlayerConnected to the viewer to spawn a ghost actor client-side.
        /// Binary packet layout is strictly synchronized with Provider.WriteConnectedMessage.
        /// </summary>
        public static void SendSpawnGhost(
            ITransportConnection viewerConnection,
            GhostActorNetHandle ghost,
            ReplayActorProfile profile,
            Vector3 initialPos,
            byte initialYaw)
        {
            NetMessages.SendMessageToClient(
                EClientMessage.PlayerConnected,
                ENetReliability.Reliable,
                viewerConnection,
                (NetPakWriter writer) =>
                {
                    writer.WriteNetId(ghost.BaseNetId);            // SteamPlayer NetId (+0)
                    writer.WriteSteamID(ghost.FakeSteamId);        // CSteamID (!= viewer SteamID)
                    writer.WriteUInt8(0);                          // characterID
                    writer.WriteString(profile.PlayerName);        // playerName
                    writer.WriteString(profile.CharacterName);     // characterName
                    writer.WriteClampedVector3(initialPos);        // initial position
                    writer.WriteUInt8(initialYaw);                 // initial yaw
                    writer.WriteBit(profile.IsPro);                // isPro
                    writer.WriteBit(false);                        // isAdmin
                    writer.WriteUInt8(ghost.ChannelId);            // channel (e.g. 254, 253...)
                    writer.WriteSteamID(profile.GroupId);          // group
                    writer.WriteString(profile.NickName);          // nickName
                    writer.WriteUInt8(profile.Face);               // face
                    writer.WriteUInt8(profile.Hair);               // hair
                    writer.WriteUInt8(profile.Beard);              // beard
                    writer.WriteColor32RGB(profile.Skin);          // skin
                    writer.WriteColor32RGB(profile.Color);         // color
                    writer.WriteColor32RGB(profile.MarkerColor);   // markerColor
                    writer.WriteColor32RGB(profile.BeardColor);    // beardColor
                    writer.WriteBit(profile.IsLeftHanded);         // isLeftHanded
                    writer.WriteInt32(profile.ShirtItem);          // cosmetic shirt
                    writer.WriteInt32(profile.PantsItem);          // cosmetic pants
                    writer.WriteInt32(profile.HatItem);            // cosmetic hat
                    writer.WriteInt32(profile.BackpackItem);       // cosmetic backpack
                    writer.WriteInt32(profile.VestItem);           // cosmetic vest
                    writer.WriteInt32(profile.MaskItem);           // cosmetic mask
                    writer.WriteInt32(profile.GlassesItem);        // cosmetic glasses

                    int[] skinItems = profile.SkinItems ?? Array.Empty<int>();
                    writer.WriteUInt8((byte)skinItems.Length);
                    foreach (int skin in skinItems) writer.WriteInt32(skin);

                    string[] skinTags = profile.SkinTags ?? Array.Empty<string>();
                    writer.WriteUInt8((byte)skinTags.Length);
                    foreach (string tag in skinTags) writer.WriteString(tag);

                    string[] skinDynProps = profile.SkinDynamicProps ?? Array.Empty<string>();
                    writer.WriteUInt8((byte)skinDynProps.Length);
                    foreach (string prop in skinDynProps) writer.WriteString(prop);

                    writer.WriteEnum(profile.Skillset);            // skillset
                    writer.WriteString(profile.Language ?? "English");
                });
        }

        /// <summary>
        /// Sends EClientMessage.PlayerDisconnected to the viewer to clean up the ghost model cleanly.
        /// </summary>
        public static void SendDespawnGhost(ITransportConnection viewerConnection, GhostActorNetHandle ghost)
        {
            NetMessages.SendMessageToClient(
                EClientMessage.PlayerDisconnected,
                ENetReliability.Reliable,
                viewerConnection,
                (NetPakWriter writer) =>
                {
                    writer.WriteNetId(ghost.BaseNetId);
                });
        }

        /// <summary>
        /// Sends player positions using PlayerManager.SendPlayerStates.
        /// Increments PlayerManager.seq so client snapshot interpolation applies cleanly without dropping packets.
        /// </summary>
        public static void SendGhostStates(
            ITransportConnection viewerConnection,
            IReadOnlyList<(byte channelId, Vector3 position, byte pitch, byte yaw)> states)
        {
            if (states == null || states.Count == 0) return;

            uint nextSeq = NetMethodCache.GetAndIncrementSeq();

            NetMethodCache.SendPlayerStates.Invoke(
                ENetReliability.Unreliable,
                viewerConnection,
                (NetPakWriter writer) =>
                {
                    writer.WriteUInt32(nextSeq);
                    writer.WriteUInt16((ushort)states.Count);
                    for (int i = 0; i < states.Count; i++)
                    {
                        var s = states[i];
                        writer.WriteUInt8(s.channelId);
                        writer.WriteClampedVector3(s.position);
                        writer.WriteUInt8(s.pitch);
                        writer.WriteUInt8(s.yaw);
                    }
                });
        }

        /// <summary>
        /// Changes actor stance (Stand, Crouch, Prone, Drive, Sit).
        /// </summary>
        public static void SendStance(ITransportConnection viewerConnection, GhostActorNetHandle ghost, EPlayerStance stance)
        {
            NetMethodCache.SendStance.Invoke(ghost.StanceNetId, ENetReliability.Reliable, viewerConnection, stance);
        }

        /// <summary>
        /// Changes lean angle (0 = none, 1 = left, 2 = right).
        /// </summary>
        public static void SendLean(ITransportConnection viewerConnection, GhostActorNetHandle ghost, byte lean)
        {
            NetMethodCache.SendLean.Invoke(ghost.AnimatorNetId, ENetReliability.Reliable, viewerConnection, lean);
        }

        /// <summary>
        /// Plays an animation gesture (Wave, Point, Surrender, Arrest, etc.).
        /// </summary>
        public static void SendGesture(ITransportConnection viewerConnection, GhostActorNetHandle ghost, EPlayerGesture gesture)
        {
            NetMethodCache.SendGesture.Invoke(ghost.AnimatorNetId, ENetReliability.Reliable, viewerConnection, gesture);
        }

        /// <summary>
        /// Equips an item or weapon in hands. Requires an allocated useableNetId for weapons/tools.
        /// </summary>
        public static void SendEquip(
            ITransportConnection viewerConnection,
            GhostActorNetHandle ghost,
            byte page,
            byte x,
            byte y,
            Guid assetGuid,
            byte quality,
            byte[]? state,
            NetId useableNetId)
        {
            ghost.ActiveUseableNetId = useableNetId;
            NetMethodCache.SendEquip.Invoke(
                ghost.EquipmentNetId,
                ENetReliability.Reliable,
                viewerConnection,
                page,
                x,
                y,
                assetGuid,
                quality,
                state ?? Array.Empty<byte>(),
                useableNetId);
        }

        /// <summary>
        /// Dequips any currently held item.
        /// </summary>
        public static void SendDequip(ITransportConnection viewerConnection, GhostActorNetHandle ghost)
        {
            if (ghost.ActiveUseableNetId != NetId.INVALID)
            {
                NetIdBlockPool.ReleaseUseableId(ghost.ActiveUseableNetId);
                ghost.ActiveUseableNetId = NetId.INVALID;
            }

            NetMethodCache.SendEquip.Invoke(
                ghost.EquipmentNetId,
                ENetReliability.Reliable,
                viewerConnection,
                255,
                255,
                255,
                Guid.Empty,
                0,
                Array.Empty<byte>(),
                NetId.INVALID);
        }

        /// <summary>
        /// Sends gunfire sound and muzzle flash for currently equipped weapon.
        /// </summary>
        public static void SendPlayShoot(ITransportConnection viewerConnection, GhostActorNetHandle ghost)
        {
            if (ghost.ActiveUseableNetId == NetId.INVALID) return;
            NetMethodCache.SendPlayShoot.Invoke(ghost.ActiveUseableNetId, ENetReliability.Unreliable, viewerConnection);
        }

        /// <summary>
        /// Sends visual bullet tracer or projectile effect.
        /// </summary>
        public static void SendPlayProject(
            ITransportConnection viewerConnection,
            GhostActorNetHandle ghost,
            Vector3 origin,
            Vector3 direction,
            ushort barrelId,
            ushort magazineId)
        {
            if (ghost.ActiveUseableNetId == NetId.INVALID) return;
            NetMethodCache.SendPlayProject.Invoke(
                ghost.ActiveUseableNetId,
                ENetReliability.Unreliable,
                viewerConnection,
                origin,
                direction,
                barrelId,
                magazineId);
        }

        /// <summary>
        /// Plays reload animation for the equipped weapon.
        /// </summary>
        public static void SendPlayReload(ITransportConnection viewerConnection, GhostActorNetHandle ghost, bool hammer)
        {
            if (ghost.ActiveUseableNetId == NetId.INVALID) return;
            NetMethodCache.SendPlayReload.Invoke(ghost.ActiveUseableNetId, ENetReliability.Reliable, viewerConnection, hammer);
        }

        /// <summary>
        /// Starts aiming down sights.
        /// </summary>
        public static void SendPlayAimStart(ITransportConnection viewerConnection, GhostActorNetHandle ghost)
        {
            if (ghost.ActiveUseableNetId == NetId.INVALID) return;
            NetMethodCache.SendPlayAimStart.Invoke(ghost.ActiveUseableNetId, ENetReliability.Reliable, viewerConnection);
        }

        /// <summary>
        /// Stops aiming down sights.
        /// </summary>
        public static void SendPlayAimStop(ITransportConnection viewerConnection, GhostActorNetHandle ghost)
        {
            if (ghost.ActiveUseableNetId == NetId.INVALID) return;
            NetMethodCache.SendPlayAimStop.Invoke(ghost.ActiveUseableNetId, ENetReliability.Reliable, viewerConnection);
        }

        /// <summary>
        /// Sends player death, causing ragdoll physics and sound on the viewer's client.
        /// </summary>
        public static void SendDead(
            ITransportConnection viewerConnection,
            GhostActorNetHandle ghost,
            Vector3 ragdollForce,
            ERagdollEffect ragdollEffect = ERagdollEffect.NONE)
        {
            NetMethodCache.SendDead.Invoke(ghost.LifeNetId, ENetReliability.Reliable, viewerConnection, ragdollForce, ragdollEffect);
        }

        /// <summary>
        /// Revives actor from death (critical for rewind / replay looping).
        /// </summary>
        public static void SendRevive(ITransportConnection viewerConnection, GhostActorNetHandle ghost, Vector3 position, byte angle)
        {
            NetMethodCache.SendRevive.Invoke(ghost.LifeNetId, ENetReliability.Reliable, viewerConnection, position, angle);
        }

        /// <summary>
        /// Plays damage flash and direction on actor.
        /// </summary>
        public static void SendDamaged(
            ITransportConnection viewerConnection,
            GhostActorNetHandle ghost,
            byte damageAmount,
            Vector3 damageDirection)
        {
            NetMethodCache.SendDamagedEvent.Invoke(ghost.LifeNetId, ENetReliability.Reliable, viewerConnection, damageAmount, damageDirection);
        }

        /// <summary>
        /// Sends atomic full clothing state to the ghost actor.
        /// CRITICAL: In Unturned, remote player meshes are hidden (isHiddenWaitingForClothing = true)
        /// until ReceiveClothingState is received, which triggers NotifyClothingIsVisible().
        /// </summary>
        public static void SendClothingState(
            ITransportConnection viewerConnection,
            GhostActorNetHandle ghost,
            ReplayActorProfile profile)
        {
            NetMethodCache.SendClothingState.Invoke(
                ghost.ClothingNetId,
                ENetReliability.Reliable,
                viewerConnection,
                (NetPakWriter writer) =>
                {
                    writer.WriteGuid(profile.ShirtGuid);
                    writer.WriteUInt8(profile.ShirtQuality);
                    writer.WriteStateArray(profile.ShirtState ?? Array.Empty<byte>());

                    writer.WriteGuid(profile.PantsGuid);
                    writer.WriteUInt8(profile.PantsQuality);
                    writer.WriteStateArray(profile.PantsState ?? Array.Empty<byte>());

                    writer.WriteGuid(profile.HatGuid);
                    writer.WriteUInt8(profile.HatQuality);
                    writer.WriteStateArray(profile.HatState ?? Array.Empty<byte>());

                    writer.WriteGuid(profile.BackpackGuid);
                    writer.WriteUInt8(profile.BackpackQuality);
                    writer.WriteStateArray(profile.BackpackState ?? Array.Empty<byte>());

                    writer.WriteGuid(profile.VestGuid);
                    writer.WriteUInt8(profile.VestQuality);
                    writer.WriteStateArray(profile.VestState ?? Array.Empty<byte>());

                    writer.WriteGuid(profile.MaskGuid);
                    writer.WriteUInt8(profile.MaskQuality);
                    writer.WriteStateArray(profile.MaskState ?? Array.Empty<byte>());

                    writer.WriteGuid(profile.GlassesGuid);
                    writer.WriteUInt8(profile.GlassesQuality);
                    writer.WriteStateArray(profile.GlassesState ?? Array.Empty<byte>());

                    writer.WriteBit(true); // isVisual
                    writer.WriteBit(true); // isSkinned
                    writer.WriteBit(true); // isMythic
                });
        }

        /// <summary>
        /// Sends initial clothing, stance, and held item right after spawn.
        /// </summary>
        public static void SendInitialProfileState(
            ITransportConnection viewerConnection,
            GhostActorNetHandle ghost,
            ReplayActorProfile profile)
        {
            // 1. Send atomic full clothing state (CRITICAL: reveals ghost 3D mesh via NotifyClothingIsVisible)
            SendClothingState(viewerConnection, ghost, profile);

            // 2. Set stance (always explicitly sync stance so rewinds reset to initial)
            SendStance(viewerConnection, ghost, profile.InitialStance);

            // 3. Equip starting held item if any, otherwise dequip any currently held weapon
            if (profile.InitialEquipGuid != Guid.Empty)
            {
                NetId useableId = ghost.ActiveUseableNetId != NetId.INVALID ? ghost.ActiveUseableNetId : NetIdBlockPool.ClaimUseableId();
                SendEquip(viewerConnection, ghost, 0, 0, 0, profile.InitialEquipGuid, profile.InitialEquipQuality, profile.InitialEquipState, useableId);
            }
            else if (ghost.ActiveUseableNetId != NetId.INVALID)
            {
                SendDequip(viewerConnection, ghost);
            }
        }
    }
}
