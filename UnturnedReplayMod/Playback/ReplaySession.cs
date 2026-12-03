using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using ILogger = Microsoft.Extensions.Logging.ILogger;
using SDG.NetTransport;
using SDG.Unturned;
using Steamworks;
using UnturnedReplay.Configuration;
using UnturnedReplay.Models;
using UnturnedReplay.Network;
using UnityEngine;

namespace UnturnedReplay.Playback
{
    /// <summary>
    /// Controls execution of a single replay clip playback for one specific viewer.
    /// Manages ghost actors, time stepping, interpolation, seeking, and discrete event dispatch.
    /// </summary>
    public sealed class ReplaySession : IDisposable
    {
        private readonly ILogger m_Logger;
        public ReplayClip Clip { get; }
        public SteamPlayer Viewer { get; }
        public ITransportConnection ViewerConnection => Viewer.transportConnection;

        public float CurrentTime { get; private set; }
        public float PlaybackSpeed { get; set; } = 1.0f;
        public bool IsPaused { get; set; }
        public bool IsRunning { get; private set; }
        public bool IsCompleted { get; private set; }

        public event Action<ReplaySession>? OnSessionEnded;

        private GhostActorNetHandle[]? m_GhostHandles;
        private CancellationTokenSource? m_Cts;
        private int m_NextEventIndex;

        private Vector3 m_OriginalViewerPos;
        private float m_OriginalViewerYaw;
        private readonly bool[] m_ActorDeadFlags;

        public ReplaySession(ReplayClip clip, SteamPlayer viewer, ILogger logger)
        {
            Clip = clip;
            Viewer = viewer;
            m_Logger = logger;
            m_ActorDeadFlags = new bool[clip.Actors.Count];
        }

        public async UniTask<bool> StartAsync()
        {
            if (IsRunning || Viewer.player == null || ViewerConnection == null) return false;

            await UniTask.SwitchToMainThread();

            // 1. Determine focus point (center of actors or first actor starting position)
            Vector3 focusPoint = Viewer.player.transform.position;
            if (Clip.Ticks.Count > 0 && Clip.Ticks[0].Samples.Length > 0)
            {
                focusPoint = Clip.Ticks[0].Samples[0].Position;
            }

            // 2. Prepare viewer (invulnerability + vantage teleport)
            ViewerController.PrepareViewer(Viewer.player, focusPoint, out m_OriginalViewerPos, out m_OriginalViewerYaw);

            // 3. Allocate and spawn ghost actors
            var usedChannels = new HashSet<byte>();
            foreach (var client in Provider.clients)
            {
                usedChannels.Add((byte)client.channel);
            }

            byte currentChannel = 254;
            m_GhostHandles = new GhostActorNetHandle[Clip.Actors.Count];

            for (int i = 0; i < Clip.Actors.Count; i++)
            {
                while (usedChannels.Contains(currentChannel) && currentChannel > 1)
                {
                    currentChannel--;
                }
                usedChannels.Add(currentChannel);

                NetId baseId = NetIdBlockPool.ClaimBlock();
                ulong fakeSteamIdNum = 76561199000000000UL + (ulong)baseId.id;
                if (fakeSteamIdNum == Viewer.playerID.steamID.m_SteamID) fakeSteamIdNum += 9999UL;

                var ghost = new GhostActorNetHandle(baseId, currentChannel, new CSteamID(fakeSteamIdNum));
                m_GhostHandles[i] = ghost;

                var profile = Clip.Actors[i];
                Vector3 initialPos = focusPoint;
                byte initialYaw = 0;

                // Find initial tick position if available
                if (Clip.Ticks.Count > 0)
                {
                    foreach (var s in Clip.Ticks[0].Samples)
                    {
                        if (s.ActorIndex == i)
                        {
                            initialPos = s.Position;
                            initialYaw = s.Yaw;
                            break;
                        }
                    }
                }

                ReplayPacketSender.SendSpawnGhost(ViewerConnection, ghost, profile, initialPos, initialYaw);
                ReplayPacketSender.SendInitialProfileState(ViewerConnection, ghost, profile);
            }

            // 4. Start playback loop
            IsRunning = true;
            CurrentTime = 0f;
            m_NextEventIndex = 0;
            m_Cts = new CancellationTokenSource();

            PlaybackLoopAsync(m_Cts.Token).Forget();
            return true;
        }

        private async UniTaskVoid PlaybackLoopAsync(CancellationToken token)
        {
            try
            {
                float lastStepTime = Time.realtimeSinceStartup;

                while (!token.IsCancellationRequested && IsRunning)
                {
                    await UniTask.Delay(50, cancellationToken: token); // 20 Hz
                    await UniTask.SwitchToMainThread(cancellationToken: token);

                    float now = Time.realtimeSinceStartup;
                    float delta = now - lastStepTime;
                    lastStepTime = now;

                    if (Viewer.player == null || ViewerConnection == null)
                    {
                        break;
                    }

                    if (IsPaused)
                    {
                        continue;
                    }

                    float previousTime = CurrentTime;
                    CurrentTime += delta * PlaybackSpeed;

                    if (CurrentTime >= Clip.Duration)
                    {
                        CurrentTime = Clip.Duration;
                        ApplyInterpolatedFrame(CurrentTime);
                        DispatchEventsInRange(previousTime, CurrentTime);
                        IsCompleted = true;

                        // Give the viewer a moment to absorb the final scene/ragdoll before kicking back
                        var config = UnturnedReplayPlugin.Instance?.Configuration.Get<ReplayPluginConfiguration>() ?? new ReplayPluginConfiguration();
                        float holdSeconds = Mathf.Clamp(config.PlaybackEndHoldSeconds, 0.5f, 5.0f);
                        try
                        {
                            await UniTask.Delay(TimeSpan.FromSeconds(holdSeconds), cancellationToken: token);
                        }
                        catch (OperationCanceledException)
                        {
                        }
                        break;
                    }

                    ApplyInterpolatedFrame(CurrentTime);
                    DispatchEventsInRange(previousTime, CurrentTime);
                }
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception ex)
            {
                m_Logger.LogError(ex, "Exception in ReplaySession playback loop");
            }
            finally
            {
                await UniTask.SwitchToMainThread();
                Stop();
            }
        }

        private void ApplyInterpolatedFrame(float time)
        {
            if (Clip.Ticks.Count == 0 || m_GhostHandles == null) return;

            // Find surrounding ticks
            ReplayTick? tickA = null;
            ReplayTick? tickB = null;

            for (int i = 0; i < Clip.Ticks.Count; i++)
            {
                if (Clip.Ticks[i].Timestamp <= time)
                {
                    tickA = Clip.Ticks[i];
                }
                else
                {
                    tickB = Clip.Ticks[i];
                    break;
                }
            }

            tickA ??= Clip.Ticks[0];
            tickB ??= tickA;

            float t = tickA.Timestamp == tickB.Timestamp
                ? 0f
                : Mathf.InverseLerp(tickA.Timestamp, tickB.Timestamp, time);

            var states = new List<(byte channelId, Vector3 pos, byte pitch, byte yaw)>(Clip.Actors.Count);

            for (ushort actorIdx = 0; actorIdx < Clip.Actors.Count; actorIdx++)
            {
                var ghost = m_GhostHandles[actorIdx];
                if (ghost == null) continue;

                ActorFrameSample? sampleA = null;
                ActorFrameSample? sampleB = null;

                for (int s = 0; s < tickA.Samples.Length; s++)
                {
                    if (tickA.Samples[s].ActorIndex == actorIdx) { sampleA = tickA.Samples[s]; break; }
                }

                for (int s = 0; s < tickB.Samples.Length; s++)
                {
                    if (tickB.Samples[s].ActorIndex == actorIdx) { sampleB = tickB.Samples[s]; break; }
                }

                if (!sampleA.HasValue && !sampleB.HasValue) continue;

                var a = sampleA ?? sampleB!.Value;
                var b = sampleB ?? sampleA!.Value;

                Vector3 lerpedPos = Vector3.Lerp(a.Position, b.Position, t);
                byte lerpedPitch = (byte)Mathf.RoundToInt(Mathf.Lerp(a.Pitch, b.Pitch, t));
                byte lerpedYaw = MeasurementTool.angleToByte(
                    Mathf.LerpAngle(MeasurementTool.byteToAngle(a.Yaw), MeasurementTool.byteToAngle(b.Yaw), t));

                states.Add((ghost.ChannelId, lerpedPos, lerpedPitch, lerpedYaw));
            }

            if (states.Count > 0)
            {
                ReplayPacketSender.SendGhostStates(ViewerConnection, states);
            }
        }

        private void DispatchEventsInRange(float fromTime, float toTime)
        {
            if (m_GhostHandles == null) return;

            while (m_NextEventIndex < Clip.Events.Count)
            {
                var ev = Clip.Events[m_NextEventIndex];
                if (ev.Timestamp > toTime) break;

                if (ev.Timestamp >= fromTime)
                {
                    DispatchEvent(ev, allowAudioVisual: true);
                }
                m_NextEventIndex++;
            }
        }

        private void DispatchEvent(ReplayEvent ev, bool allowAudioVisual)
        {
            if (m_GhostHandles == null || ev.ActorIndex >= m_GhostHandles.Length) return;
            var ghost = m_GhostHandles[ev.ActorIndex];
            if (ghost == null) return;

            switch (ev.Type)
            {
                case ReplayEventType.StanceChanged:
                    ReplayPacketSender.SendStance(ViewerConnection, ghost, (EPlayerStance)ev.ByteData);
                    break;

                case ReplayEventType.LeanChanged:
                    ReplayPacketSender.SendLean(ViewerConnection, ghost, ev.ByteData);
                    break;

                case ReplayEventType.GesturePlayed:
                    if (allowAudioVisual)
                        ReplayPacketSender.SendGesture(ViewerConnection, ghost, (EPlayerGesture)ev.ByteData);
                    break;

                case ReplayEventType.ClothingChanged:
                    var slot = (ClothingSlot)ev.ByteData;
                    ApplyClothingEvent(ghost, slot, ev.GuidData, ev.Quality, ev.State);
                    break;

                case ReplayEventType.Equip:
                    if (ghost.ActiveUseableNetId == NetId.INVALID)
                    {
                        ghost.ActiveUseableNetId = NetIdBlockPool.ClaimUseableId();
                    }
                    ReplayPacketSender.SendEquip(ViewerConnection, ghost, ev.ByteData, (byte)ev.ExtraData1, (byte)ev.ExtraData2, ev.GuidData, ev.Quality, ev.State, ghost.ActiveUseableNetId);
                    break;

                case ReplayEventType.Dequip:
                    ReplayPacketSender.SendDequip(ViewerConnection, ghost);
                    break;

                case ReplayEventType.GunShoot:
                    if (allowAudioVisual)
                        ReplayPacketSender.SendPlayShoot(ViewerConnection, ghost);
                    break;

                case ReplayEventType.GunProject:
                    if (allowAudioVisual)
                        ReplayPacketSender.SendPlayProject(ViewerConnection, ghost, ev.VectorData1, ev.VectorData2, ev.ExtraData1, ev.ExtraData2);
                    break;

                case ReplayEventType.GunReload:
                    if (allowAudioVisual)
                        ReplayPacketSender.SendPlayReload(ViewerConnection, ghost, ev.BoolData);
                    break;

                case ReplayEventType.GunAimStart:
                    ReplayPacketSender.SendPlayAimStart(ViewerConnection, ghost);
                    break;

                case ReplayEventType.GunAimStop:
                    ReplayPacketSender.SendPlayAimStop(ViewerConnection, ghost);
                    break;

                case ReplayEventType.ActorDamaged:
                    if (allowAudioVisual)
                        ReplayPacketSender.SendDamaged(ViewerConnection, ghost, ev.ByteData, ev.VectorData1);
                    break;

                case ReplayEventType.ActorDied:
                    m_ActorDeadFlags[ev.ActorIndex] = true;
                    ReplayPacketSender.SendDead(ViewerConnection, ghost, ev.VectorData1, (ERagdollEffect)ev.ByteData);
                    break;

                case ReplayEventType.ActorRevived:
                    m_ActorDeadFlags[ev.ActorIndex] = false;
                    ReplayPacketSender.SendRevive(ViewerConnection, ghost, ev.VectorData1, ev.ByteData);
                    break;

                case ReplayEventType.WorldEffect:
                    if (allowAudioVisual && ev.GuidData != Guid.Empty && Viewer.player != null)
                    {
                        var fxParams = new TriggerEffectParameters(ev.GuidData)
                        {
                            position = ev.VectorData1,
                            reliable = true
                        };
                        fxParams.SetRelevantPlayer(Viewer);
                        EffectManager.triggerEffect(fxParams);
                    }
                    break;
            }
        }

        private void ApplyClothingEvent(GhostActorNetHandle ghost, ClothingSlot slot, Guid guid, byte quality, byte[]? state)
        {
            byte[] s = state ?? Array.Empty<byte>();
            switch (slot)
            {
                case ClothingSlot.Shirt:
                    NetMethodCache.SendWearShirt.Invoke(ghost.ClothingNetId, ENetReliability.Reliable, ViewerConnection, guid, quality, s, false);
                    break;
                case ClothingSlot.Pants:
                    NetMethodCache.SendWearPants.Invoke(ghost.ClothingNetId, ENetReliability.Reliable, ViewerConnection, guid, quality, s, false);
                    break;
                case ClothingSlot.Hat:
                    NetMethodCache.SendWearHat.Invoke(ghost.ClothingNetId, ENetReliability.Reliable, ViewerConnection, guid, quality, s, false);
                    break;
                case ClothingSlot.Backpack:
                    NetMethodCache.SendWearBackpack.Invoke(ghost.ClothingNetId, ENetReliability.Reliable, ViewerConnection, guid, quality, s, false);
                    break;
                case ClothingSlot.Vest:
                    NetMethodCache.SendWearVest.Invoke(ghost.ClothingNetId, ENetReliability.Reliable, ViewerConnection, guid, quality, s, false);
                    break;
                case ClothingSlot.Mask:
                    NetMethodCache.SendWearMask.Invoke(ghost.ClothingNetId, ENetReliability.Reliable, ViewerConnection, guid, quality, s, false);
                    break;
                case ClothingSlot.Glasses:
                    NetMethodCache.SendWearGlasses.Invoke(ghost.ClothingNetId, ENetReliability.Reliable, ViewerConnection, guid, quality, s, false);
                    break;
            }
        }

        /// <summary>
        /// Seeks playback to a specific timestamp, accurately resolving intermediate actor state.
        /// </summary>
        public void Seek(float targetTime)
        {
            if (!IsRunning || m_GhostHandles == null) return;

            targetTime = Mathf.Clamp(targetTime, 0f, Clip.Duration);

            if (targetTime < CurrentTime)
            {
                // Rewind: reset ghost actors to starting state
                for (ushort i = 0; i < Clip.Actors.Count; i++)
                {
                    var ghost = m_GhostHandles[i];
                    if (ghost == null) continue;

                    if (m_ActorDeadFlags[i])
                    {
                        m_ActorDeadFlags[i] = false;
                        ReplayPacketSender.SendRevive(ViewerConnection, ghost, Vector3.zero, 0);
                    }

                    var profile = Clip.Actors[i];
                    ReplayPacketSender.SendInitialProfileState(ViewerConnection, ghost, profile);
                }

                // Fast-forward state events from 0 to targetTime
                m_NextEventIndex = 0;
                while (m_NextEventIndex < Clip.Events.Count && Clip.Events[m_NextEventIndex].Timestamp <= targetTime)
                {
                    DispatchEvent(Clip.Events[m_NextEventIndex], allowAudioVisual: false);
                    m_NextEventIndex++;
                }
            }
            else
            {
                // Fast-forward from CurrentTime to targetTime
                while (m_NextEventIndex < Clip.Events.Count && Clip.Events[m_NextEventIndex].Timestamp <= targetTime)
                {
                    DispatchEvent(Clip.Events[m_NextEventIndex], allowAudioVisual: false);
                    m_NextEventIndex++;
                }
            }

            CurrentTime = targetTime;
            ApplyInterpolatedFrame(CurrentTime);
        }

        public void Stop()
        {
            if (!IsRunning) return;
            IsRunning = false;

            m_Cts?.Cancel();
            m_Cts?.Dispose();
            m_Cts = null;

            // Despawn ghosts and reclaim pooled NetIds
            if (m_GhostHandles != null)
            {
                for (int i = 0; i < m_GhostHandles.Length; i++)
                {
                    var ghost = m_GhostHandles[i];
                    if (ghost == null) continue;

                    try
                    {
                        if (ViewerConnection != null)
                        {
                            ReplayPacketSender.SendDespawnGhost(ViewerConnection, ghost);
                        }
                    }
                    catch
                    {
                    }

                    if (ghost.ActiveUseableNetId != NetId.INVALID)
                    {
                        NetIdBlockPool.ReleaseUseableId(ghost.ActiveUseableNetId);
                        ghost.ActiveUseableNetId = NetId.INVALID;
                    }

                    NetIdBlockPool.ReleaseBlock(ghost.BaseNetId);
                }
                m_GhostHandles = null;
            }

            // Restore viewer position and remove invulnerability
            if (Viewer.player != null)
            {
                ViewerController.RestoreViewer(Viewer.player, m_OriginalViewerPos, m_OriginalViewerYaw);
            }

            OnSessionEnded?.Invoke(this);
        }

        public void Dispose()
        {
            Stop();
        }
    }
}
