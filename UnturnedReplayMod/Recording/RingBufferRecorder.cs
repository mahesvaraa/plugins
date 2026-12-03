using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Logging;
using OpenMod.API.Ioc;
using SDG.Unturned;
using UnturnedReplay.Models;
using UnturnedReplay.Patches;
using UnityEngine;

namespace UnturnedReplay.Recording
{
    [Service]
    public interface IRingBufferRecorder
    {
        bool IsRunning { get; }
        void StartBuffer(float bufferDurationSeconds = 15f);
        void StopBuffer();
        void RecordPlayerDied(PlayerLife sender, EDeathCause cause, ELimb limb, Steamworks.CSteamID instigator);
        ReplayClip? SliceClip(float durationSeconds, Vector3 centerPos, float maxRadius);
    }

    [PluginServiceImplementation(Lifetime = Microsoft.Extensions.DependencyInjection.ServiceLifetime.Singleton)]
    public class RingBufferRecorder : IRingBufferRecorder, IDisposable
    {
        private readonly ILogger<RingBufferRecorder> m_Logger;

        private bool m_IsRunning;
        private CancellationTokenSource? m_Cts;
        private float m_BufferDuration = 15f;

        private readonly LinkedList<ReplayTick> m_Ticks = new();
        private readonly LinkedList<ReplayEvent> m_Events = new();
        private readonly Dictionary<ulong, ReplayActorProfile> m_KnownProfiles = new();

        private readonly Dictionary<ulong, EPlayerStance> m_LastStance = new();
        private readonly Dictionary<ulong, byte> m_LastLean = new();
        private readonly Dictionary<ulong, float> m_LastDeathTimestamp = new();

        public bool IsRunning => m_IsRunning;

        public RingBufferRecorder(ILogger<RingBufferRecorder> logger)
        {
            m_Logger = logger;
        }

        public void StartBuffer(float bufferDurationSeconds = 15f)
        {
            if (m_IsRunning) return;

            m_BufferDuration = Mathf.Max(5f, bufferDurationSeconds);
            m_IsRunning = true;
            m_Ticks.Clear();
            m_Events.Clear();
            m_KnownProfiles.Clear();
            m_LastStance.Clear();
            m_LastLean.Clear();
            m_LastDeathTimestamp.Clear();

            foreach (var client in Provider.clients)
            {
                if (client?.player == null) continue;
                ulong steamId = client.playerID.steamID.m_SteamID;
                m_KnownProfiles[steamId] = ReplayActorProfile.CreateFromPlayer(client);
                m_LastStance[steamId] = client.player.stance?.stance ?? EPlayerStance.STAND;
                m_LastLean[steamId] = (byte)(client.player.animator?.lean ?? 0);
                SubscribePlayer(client.player);
            }

            SubscribeGlobal();

            m_Cts = new CancellationTokenSource();
            BufferLoopAsync(m_Cts.Token).Forget();

            m_Logger.LogInformation($"RingBufferRecorder started with duration {m_BufferDuration}s.");
        }

        public void StopBuffer()
        {
            if (!m_IsRunning) return;

            m_IsRunning = false;
            m_Cts?.Cancel();
            m_Cts?.Dispose();
            m_Cts = null;

            UnsubscribeGlobal();
            m_Ticks.Clear();
            m_Events.Clear();
            m_KnownProfiles.Clear();
            m_LastDeathTimestamp.Clear();

            m_Logger.LogInformation("RingBufferRecorder stopped.");
        }

        private async UniTaskVoid BufferLoopAsync(CancellationToken token)
        {
            try
            {
                while (!token.IsCancellationRequested)
                {
                    await UniTask.Delay(50, cancellationToken: token); // 20 Hz
                    await UniTask.SwitchToMainThread(cancellationToken: token);

                    if (!m_IsRunning) break;

                    float now = Time.realtimeSinceStartup;
                    float cutoff = now - m_BufferDuration;

                    // Prune old ticks
                    while (m_Ticks.Count > 0 && m_Ticks.First.Value.Timestamp < cutoff)
                    {
                        m_Ticks.RemoveFirst();
                    }

                    // Prune old events and apply them to base profiles so profiles stay synced to cutoff
                    while (m_Events.Count > 0 && m_Events.First.Value.Timestamp < cutoff)
                    {
                        var ev = m_Events.First.Value;
                        if (m_LocalIdToSteamId.TryGetValue(ev.ActorIndex, out var steamId) &&
                            m_KnownProfiles.TryGetValue(steamId, out var profile))
                        {
                            profile.ApplyEvent(ev);
                        }
                        m_Events.RemoveFirst();
                    }

                    var samples = new List<ActorFrameSample>(Provider.clients.Count);

                    for (int i = 0; i < Provider.clients.Count; i++)
                    {
                        var client = Provider.clients[i];
                        if (client?.player == null) continue;

                        ulong steamId = client.playerID.steamID.m_SteamID;
                        if (!m_KnownProfiles.ContainsKey(steamId))
                        {
                            m_KnownProfiles[steamId] = ReplayActorProfile.CreateFromPlayer(client);
                            SubscribePlayer(client.player);
                        }

                        Vector3 pos;
                        byte pitch;
                        byte yaw;

                        if (client.player.movement != null && client.player.movement.hasMostRecentlyAddedUpdate)
                        {
                            var state = client.player.movement.mostRecentlyAddedUpdate;
                            pos = state.pos;
                            pitch = state.angle;
                            yaw = state.rot;
                        }
                        else
                        {
                            pos = client.player.transform.position;
                            pitch = (byte)Mathf.Clamp(Mathf.RoundToInt(client.player.look != null ? client.player.look.pitch : 90f), 0, 180);
                            yaw = MeasurementTool.angleToByte(client.player.transform.rotation.eulerAngles.y);
                        }

                        // We store OriginalSteamId in place of ActorIndex temporarily (actor remapping is done on slice)
                        // Casting lower 16 bits of steamId or using an index lookup:
                        // To avoid index conflicts across player connects, we map through a stable local ID:
                        ushort localActorId = GetLocalActorId(steamId);
                        samples.Add(new ActorFrameSample(localActorId, pos, pitch, yaw));

                        // Stance
                        if (client.player.stance != null)
                        {
                            var currentStance = client.player.stance.stance;
                            if (!m_LastStance.TryGetValue(steamId, out var lastStance) || lastStance != currentStance)
                            {
                                m_LastStance[steamId] = currentStance;
                                m_Events.AddLast(ReplayEvent.CreateStance(now, localActorId, currentStance));
                            }
                        }

                        // Lean
                        if (client.player.animator != null)
                        {
                            byte currentLean = (byte)client.player.animator.lean;
                            if (!m_LastLean.TryGetValue(steamId, out var lastLean) || lastLean != currentLean)
                            {
                                m_LastLean[steamId] = currentLean;
                                m_Events.AddLast(ReplayEvent.CreateLean(now, localActorId, currentLean));
                            }
                        }
                    }

                    m_Ticks.AddLast(new ReplayTick(now, samples.ToArray()));
                }
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception ex)
            {
                m_Logger.LogError(ex, "Error in ring buffer recording loop");
            }
        }

        private readonly Dictionary<ulong, ushort> m_SteamIdToLocalId = new();
        private readonly Dictionary<ushort, ulong> m_LocalIdToSteamId = new();
        private ushort m_NextLocalId = 1;

        private ushort GetLocalActorId(ulong steamId)
        {
            if (m_SteamIdToLocalId.TryGetValue(steamId, out var id)) return id;
            id = m_NextLocalId++;
            m_SteamIdToLocalId[steamId] = id;
            m_LocalIdToSteamId[id] = steamId;
            return id;
        }

        public ReplayClip? SliceClip(float durationSeconds, Vector3 centerPos, float maxRadius)
        {
            if (!m_IsRunning || m_Ticks.Count == 0) return null;

            float now = Time.realtimeSinceStartup;
            float sliceStart = Mathf.Max(0f, now - durationSeconds);
            float maxRadiusSq = maxRadius * maxRadius;

            // 1. Identify which actors were within radius during this time window
            var includedLocalIds = new HashSet<ushort>();

            foreach (var tick in m_Ticks)
            {
                if (tick.Timestamp < sliceStart) continue;

                foreach (var sample in tick.Samples)
                {
                    if ((sample.Position - centerPos).sqrMagnitude <= maxRadiusSq)
                    {
                        includedLocalIds.Add(sample.ActorIndex);
                    }
                }
            }

            if (includedLocalIds.Count == 0) return null;

            var clip = new ReplayClip
            {
                Name = $"Killcam_{DateTime.UtcNow:HHmmss}",
                RecordedAt = DateTime.UtcNow,
                Duration = now - sliceStart
            };

            // 2. Prepare actor profiles representing their exact appearance at sliceStart:
            // Clone base profiles (state at cutoff), then fast-forward
            // with events between cutoff and sliceStart.
            var clipProfiles = new Dictionary<ushort, ReplayActorProfile>();
            foreach (var localId in includedLocalIds)
            {
                if (m_LocalIdToSteamId.TryGetValue(localId, out var steamId) &&
                    m_KnownProfiles.TryGetValue(steamId, out var baseProfile))
                {
                    clipProfiles[localId] = baseProfile.Clone();
                }
            }

            foreach (var ev in m_Events)
            {
                if (ev.Timestamp >= sliceStart) break;

                if (clipProfiles.TryGetValue(ev.ActorIndex, out var profile))
                {
                    profile.ApplyEvent(ev);
                }
            }

            var localIdToClipIndex = new Dictionary<ushort, ushort>();
            foreach (var kvp in clipProfiles)
            {
                ushort clipIdx = clip.GetOrAddActor(kvp.Value);
                localIdToClipIndex[kvp.Key] = clipIdx;
            }

            // 3. Extract and re-base ticks
            foreach (var tick in m_Ticks)
            {
                if (tick.Timestamp < sliceStart) continue;

                float rebasedTimestamp = tick.Timestamp - sliceStart;
                var filteredSamples = new List<ActorFrameSample>();

                foreach (var sample in tick.Samples)
                {
                    if (localIdToClipIndex.TryGetValue(sample.ActorIndex, out var clipIdx))
                    {
                        filteredSamples.Add(new ActorFrameSample(clipIdx, sample.Position, sample.Pitch, sample.Yaw));
                    }
                }

                if (filteredSamples.Count > 0)
                {
                    clip.Ticks.Add(new ReplayTick(rebasedTimestamp, filteredSamples.ToArray()));
                }
            }

            // 4. Extract and re-base events
            foreach (var ev in m_Events)
            {
                if (ev.Timestamp < sliceStart) continue;

                if (localIdToClipIndex.TryGetValue(ev.ActorIndex, out var clipIdx))
                {
                    var rebasedEvent = new ReplayEvent
                    {
                        Timestamp = ev.Timestamp - sliceStart,
                        ActorIndex = clipIdx,
                        Type = ev.Type,
                        ByteData = ev.ByteData,
                        ExtraData1 = ev.ExtraData1,
                        ExtraData2 = ev.ExtraData2,
                        BoolData = ev.BoolData,
                        VectorData1 = ev.VectorData1,
                        VectorData2 = ev.VectorData2,
                        GuidData = ev.GuidData,
                        Quality = ev.Quality,
                        State = ev.State != null ? (byte[])ev.State.Clone() : null
                    };
                    clip.Events.Add(rebasedEvent);
                }
            }

            return clip;
        }

        private void SubscribeGlobal()
        {
            PlayerEquipment.OnUseableChanged_Global += HandleUseableChanged;
            PlayerClothing.OnShirtChanged_Global += HandleShirtChanged;
            PlayerClothing.OnPantsChanged_Global += HandlePantsChanged;
            PlayerClothing.OnHatChanged_Global += HandleHatChanged;
            PlayerClothing.OnBackpackChanged_Global += HandleBackpackChanged;
            PlayerClothing.OnVestChanged_Global += HandleVestChanged;
            PlayerClothing.OnMaskChanged_Global += HandleMaskChanged;
            PlayerClothing.OnGlassesChanged_Global += HandleGlassesChanged;

            UseableGun.onBulletSpawned += HandleBulletSpawned;
            UseableGun.OnReloading_Global += HandleReloading;
            PlayerAnimator.OnGestureChanged_Global += HandleGestureChanged;
            PlayerLife.onPlayerDied += HandlePlayerDied;
            PlayerLife.OnRevived_Global += HandlePlayerRevived;

            Patch_UseableGun_Fire.OnGunFired += HandleGunFired;
            Patch_UseableGun_StartAim.OnAimStarted += HandleAimStarted;
            Patch_UseableGun_StopAim.OnAimStopped += HandleAimStopped;
        }

        private void UnsubscribeGlobal()
        {
            PlayerEquipment.OnUseableChanged_Global -= HandleUseableChanged;
            PlayerClothing.OnShirtChanged_Global -= HandleShirtChanged;
            PlayerClothing.OnPantsChanged_Global -= HandlePantsChanged;
            PlayerClothing.OnHatChanged_Global -= HandleHatChanged;
            PlayerClothing.OnBackpackChanged_Global -= HandleBackpackChanged;
            PlayerClothing.OnVestChanged_Global -= HandleVestChanged;
            PlayerClothing.OnMaskChanged_Global -= HandleMaskChanged;
            PlayerClothing.OnGlassesChanged_Global -= HandleGlassesChanged;

            UseableGun.onBulletSpawned -= HandleBulletSpawned;
            UseableGun.OnReloading_Global -= HandleReloading;
            PlayerAnimator.OnGestureChanged_Global -= HandleGestureChanged;
            PlayerLife.onPlayerDied -= HandlePlayerDied;
            PlayerLife.OnRevived_Global -= HandlePlayerRevived;

            Patch_UseableGun_Fire.OnGunFired -= HandleGunFired;
            Patch_UseableGun_StartAim.OnAimStarted -= HandleAimStarted;
            Patch_UseableGun_StopAim.OnAimStopped -= HandleAimStopped;
        }

        private void SubscribePlayer(Player player)
        {
            if (player == null || player.channel == null || player.channel.owner == null) return;
            ulong steamId = player.channel.owner.playerID.steamID.m_SteamID;

            if (player.life != null)
            {
                player.life.onHurt += (p, damage, force, cause, limb, killer) =>
                {
                    if (!m_IsRunning) return;
                    ushort localId = GetLocalActorId(steamId);
                    m_Events.AddLast(ReplayEvent.CreateDamaged(Time.realtimeSinceStartup, localId, damage, force));
                };
            }
        }

        private void HandleShirtChanged(PlayerClothing clothing) => HandleClothingSlotChanged(clothing, ClothingSlot.Shirt);
        private void HandlePantsChanged(PlayerClothing clothing) => HandleClothingSlotChanged(clothing, ClothingSlot.Pants);
        private void HandleHatChanged(PlayerClothing clothing) => HandleClothingSlotChanged(clothing, ClothingSlot.Hat);
        private void HandleBackpackChanged(PlayerClothing clothing) => HandleClothingSlotChanged(clothing, ClothingSlot.Backpack);
        private void HandleVestChanged(PlayerClothing clothing) => HandleClothingSlotChanged(clothing, ClothingSlot.Vest);
        private void HandleMaskChanged(PlayerClothing clothing) => HandleClothingSlotChanged(clothing, ClothingSlot.Mask);
        private void HandleGlassesChanged(PlayerClothing clothing) => HandleClothingSlotChanged(clothing, ClothingSlot.Glasses);

        private void HandleClothingSlotChanged(PlayerClothing clothing, ClothingSlot slot)
        {
            if (!m_IsRunning || clothing?.player?.channel?.owner == null) return;

            // CRITICAL: Do NOT record death-induced clothing strip!
            // When a player dies in Unturned, onLifeUpdated(true) strips clothes and drops them.
            // If recorded, the replay ghost strips naked right before dying, resulting in a naked ragdoll.
            if (clothing.player.life != null && clothing.player.life.isDead) return;

            ulong steamId = clothing.player.channel.owner.playerID.steamID.m_SteamID;
            ushort localId = GetLocalActorId(steamId);
            float now = Time.realtimeSinceStartup;

            Guid guid = Guid.Empty;
            byte quality = 100;
            byte[]? state = null;

            switch (slot)
            {
                case ClothingSlot.Shirt:
                    guid = clothing.shirtAsset?.GUID ?? (Assets.find(EAssetType.ITEM, clothing.shirt) as ItemAsset)?.GUID ?? Guid.Empty;
                    quality = clothing.shirtQuality;
                    state = clothing.shirtState;
                    break;
                case ClothingSlot.Pants:
                    guid = clothing.pantsAsset?.GUID ?? (Assets.find(EAssetType.ITEM, clothing.pants) as ItemAsset)?.GUID ?? Guid.Empty;
                    quality = clothing.pantsQuality;
                    state = clothing.pantsState;
                    break;
                case ClothingSlot.Hat:
                    guid = clothing.hatAsset?.GUID ?? (Assets.find(EAssetType.ITEM, clothing.hat) as ItemAsset)?.GUID ?? Guid.Empty;
                    quality = clothing.hatQuality;
                    state = clothing.hatState;
                    break;
                case ClothingSlot.Backpack:
                    guid = clothing.backpackAsset?.GUID ?? (Assets.find(EAssetType.ITEM, clothing.backpack) as ItemAsset)?.GUID ?? Guid.Empty;
                    quality = clothing.backpackQuality;
                    state = clothing.backpackState;
                    break;
                case ClothingSlot.Vest:
                    guid = clothing.vestAsset?.GUID ?? (Assets.find(EAssetType.ITEM, clothing.vest) as ItemAsset)?.GUID ?? Guid.Empty;
                    quality = clothing.vestQuality;
                    state = clothing.vestState;
                    break;
                case ClothingSlot.Mask:
                    guid = clothing.maskAsset?.GUID ?? (Assets.find(EAssetType.ITEM, clothing.mask) as ItemAsset)?.GUID ?? Guid.Empty;
                    quality = clothing.maskQuality;
                    state = clothing.maskState;
                    break;
                case ClothingSlot.Glasses:
                    guid = clothing.glassesAsset?.GUID ?? (Assets.find(EAssetType.ITEM, clothing.glasses) as ItemAsset)?.GUID ?? Guid.Empty;
                    quality = clothing.glassesQuality;
                    state = clothing.glassesState;
                    break;
            }

            m_Events.AddLast(ReplayEvent.CreateClothing(now, localId, slot, guid, quality, state));
        }

        private void HandleUseableChanged(PlayerEquipment equipment)
        {
            if (!m_IsRunning || equipment?.player?.channel?.owner == null) return;

            // CRITICAL: Do NOT record death-induced dequips!
            // When a player dies in Unturned, onLifeUpdated(true) calls equipment.dequip() before onPlayerDied.
            // If recorded, the replay ghost dequips their weapon right before death.
            if (equipment.player.life != null && equipment.player.life.isDead) return;

            ulong steamId = equipment.player.channel.owner.playerID.steamID.m_SteamID;
            ushort localId = GetLocalActorId(steamId);
            float now = Time.realtimeSinceStartup;

            var asset = equipment.asset ?? (equipment.itemID != 0 ? Assets.find(EAssetType.ITEM, equipment.itemID) as ItemAsset : null);
            if (asset != null)
            {
                m_Events.AddLast(ReplayEvent.CreateEquip(now, localId, equipment.equippedPage, equipment.equipped_x, equipment.equipped_y, asset.GUID, equipment.quality, equipment.state));
            }
            else
            {
                m_Events.AddLast(ReplayEvent.CreateDequip(now, localId));
            }
        }

        private void HandleGunFired(UseableGun gun)
        {
            if (!m_IsRunning || gun?.player?.channel?.owner == null) return;
            ulong steamId = gun.player.channel.owner.playerID.steamID.m_SteamID;
            ushort localId = GetLocalActorId(steamId);
            m_Events.AddLast(ReplayEvent.CreateGunShoot(Time.realtimeSinceStartup, localId));
        }

        private void HandleBulletSpawned(UseableGun gun, BulletInfo bullet)
        {
            if (!m_IsRunning || gun?.player?.channel?.owner == null) return;
            ulong steamId = gun.player.channel.owner.playerID.steamID.m_SteamID;
            ushort localId = GetLocalActorId(steamId);
            Vector3 dir = gun.player.look != null && gun.player.look.aim != null ? gun.player.look.aim.forward : gun.player.transform.forward;
            m_Events.AddLast(ReplayEvent.CreateGunProject(Time.realtimeSinceStartup, localId, bullet.origin, dir, 0, 0));
        }

        private void HandleReloading(UseableGun gun)
        {
            if (!m_IsRunning || gun?.player?.channel?.owner == null) return;
            ulong steamId = gun.player.channel.owner.playerID.steamID.m_SteamID;
            ushort localId = GetLocalActorId(steamId);
            m_Events.AddLast(ReplayEvent.CreateGunReload(Time.realtimeSinceStartup, localId, false));
        }

        private void HandleAimStarted(UseableGun gun)
        {
            if (!m_IsRunning || gun?.player?.channel?.owner == null) return;
            ulong steamId = gun.player.channel.owner.playerID.steamID.m_SteamID;
            ushort localId = GetLocalActorId(steamId);
            m_Events.AddLast(ReplayEvent.CreateGunAim(Time.realtimeSinceStartup, localId, true));
        }

        private void HandleAimStopped(UseableGun gun)
        {
            if (!m_IsRunning || gun?.player?.channel?.owner == null) return;
            ulong steamId = gun.player.channel.owner.playerID.steamID.m_SteamID;
            ushort localId = GetLocalActorId(steamId);
            m_Events.AddLast(ReplayEvent.CreateGunAim(Time.realtimeSinceStartup, localId, false));
        }

        private void HandleGestureChanged(PlayerAnimator animator, EPlayerGesture gesture)
        {
            if (!m_IsRunning || animator?.player?.channel?.owner == null) return;
            ulong steamId = animator.player.channel.owner.playerID.steamID.m_SteamID;
            ushort localId = GetLocalActorId(steamId);
            m_Events.AddLast(ReplayEvent.CreateGesture(Time.realtimeSinceStartup, localId, gesture));
        }

        public void RecordPlayerDied(PlayerLife sender, EDeathCause cause, ELimb limb, Steamworks.CSteamID instigator)
        {
            if (!m_IsRunning || sender?.player?.channel?.owner == null) return;
            ulong steamId = sender.player.channel.owner.playerID.steamID.m_SteamID;
            float now = Time.realtimeSinceStartup;

            if (m_LastDeathTimestamp.TryGetValue(steamId, out var lastTime) && (now - lastTime) < 0.2f)
            {
                return; // Prevent duplicate death event in rapid succession
            }

            m_LastDeathTimestamp[steamId] = now;
            ushort localId = GetLocalActorId(steamId);
            m_Events.AddLast(ReplayEvent.CreateDied(now, localId, sender.ragdoll, ERagdollEffect.NONE));
        }

        private void HandlePlayerDied(PlayerLife sender, EDeathCause cause, ELimb limb, Steamworks.CSteamID instigator)
        {
            RecordPlayerDied(sender, cause, limb, instigator);
        }

        private void HandlePlayerRevived(PlayerLife sender)
        {
            if (!m_IsRunning || sender?.player?.channel?.owner == null) return;
            ulong steamId = sender.player.channel.owner.playerID.steamID.m_SteamID;
            ushort localId = GetLocalActorId(steamId);
            Vector3 pos = sender.player.transform.position;
            byte angle = MeasurementTool.angleToByte(sender.player.transform.rotation.eulerAngles.y);
            m_Events.AddLast(ReplayEvent.CreateRevived(Time.realtimeSinceStartup, localId, pos, angle));
        }

        public void Dispose()
        {
            StopBuffer();
        }
    }
}
