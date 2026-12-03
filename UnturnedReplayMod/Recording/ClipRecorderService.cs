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
    public interface IClipRecorderService
    {
        bool IsRecording { get; }
        ReplayClip? LastRecordedClip { get; }
        bool StartRecording(string clipName, out string error);
        ReplayClip? StopRecording();
    }

    [PluginServiceImplementation(Lifetime = Microsoft.Extensions.DependencyInjection.ServiceLifetime.Singleton)]
    public class ClipRecorderService : IClipRecorderService, IDisposable
    {
        private readonly ILogger<ClipRecorderService> m_Logger;

        private ReplayClip? m_ActiveClip;
        private CancellationTokenSource? m_Cts;
        private float m_StartTime;

        private readonly Dictionary<ulong, EPlayerStance> m_LastStance = new();
        private readonly Dictionary<ulong, byte> m_LastLean = new();
        private readonly HashSet<ulong> m_SubscribedPlayerClothing = new();

        public bool IsRecording => m_ActiveClip != null;
        public ReplayClip? LastRecordedClip { get; private set; }

        public ClipRecorderService(ILogger<ClipRecorderService> logger)
        {
            m_Logger = logger;
        }

        public bool StartRecording(string clipName, out string error)
        {
            if (IsRecording)
            {
                error = "Recording is already in progress.";
                return false;
            }

            m_ActiveClip = new ReplayClip
            {
                Name = string.IsNullOrWhiteSpace(clipName) ? $"Clip_{DateTime.UtcNow:yyyyMMdd_HHmmss}" : clipName,
                RecordedAt = DateTime.UtcNow
            };

            m_StartTime = Time.realtimeSinceStartup;
            m_LastStance.Clear();
            m_LastLean.Clear();
            m_SubscribedPlayerClothing.Clear();

            // Snapshot all existing players as initial actor profiles
            foreach (var client in Provider.clients)
            {
                if (client?.player == null) continue;
                var profile = ReplayActorProfile.CreateFromPlayer(client);
                m_ActiveClip.GetOrAddActor(profile);

                m_LastStance[client.playerID.steamID.m_SteamID] = client.player.stance?.stance ?? EPlayerStance.STAND;
                m_LastLean[client.playerID.steamID.m_SteamID] = (byte)(client.player.animator?.lean ?? 0);

                SubscribePlayerEvents(client.player);
            }

            SubscribeGlobalEvents();

            m_Cts = new CancellationTokenSource();
            RecordingLoopAsync(m_Cts.Token).Forget();

            error = string.Empty;
            m_Logger.LogInformation($"Started recording clip '{m_ActiveClip.Name}' with {m_ActiveClip.Actors.Count} actors.");
            return true;
        }

        public ReplayClip? StopRecording()
        {
            if (!IsRecording || m_ActiveClip == null)
            {
                return null;
            }

            m_Cts?.Cancel();
            m_Cts?.Dispose();
            m_Cts = null;

            UnsubscribeGlobalEvents();

            m_ActiveClip.Duration = Mathf.Max(0.05f, Time.realtimeSinceStartup - m_StartTime);
            LastRecordedClip = m_ActiveClip;

            var finishedClip = m_ActiveClip;
            m_ActiveClip = null;

            m_Logger.LogInformation($"Stopped recording clip '{finishedClip.Name}'. Duration: {finishedClip.Duration:F1}s, Ticks: {finishedClip.Ticks.Count}, Events: {finishedClip.Events.Count}, Actors: {finishedClip.Actors.Count}");
            return finishedClip;
        }

        private async UniTaskVoid RecordingLoopAsync(CancellationToken token)
        {
            try
            {
                while (!token.IsCancellationRequested)
                {
                    await UniTask.Delay(50, cancellationToken: token); // 20 Hz
                    await UniTask.SwitchToMainThread(cancellationToken: token);

                    if (m_ActiveClip == null) break;

                    float currentTimestamp = Time.realtimeSinceStartup - m_StartTime;
                    var samples = new List<ActorFrameSample>(Provider.clients.Count);

                    for (int i = 0; i < Provider.clients.Count; i++)
                    {
                        var client = Provider.clients[i];
                        if (client?.player == null) continue;

                        ulong steamId = client.playerID.steamID.m_SteamID;
                        int actorIndex = m_ActiveClip.FindActorIndex(steamId);
                        if (actorIndex < 0)
                        {
                            var profile = ReplayActorProfile.CreateFromPlayer(client);
                            actorIndex = m_ActiveClip.GetOrAddActor(profile);
                            SubscribePlayerEvents(client.player);
                        }

                        // Collect position, pitch, yaw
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

                        samples.Add(new ActorFrameSample((ushort)actorIndex, pos, pitch, yaw));

                        // Stance delta check
                        if (client.player.stance != null)
                        {
                            var currentStance = client.player.stance.stance;
                            if (!m_LastStance.TryGetValue(steamId, out var lastStance) || lastStance != currentStance)
                            {
                                m_LastStance[steamId] = currentStance;
                                m_ActiveClip.Events.Add(ReplayEvent.CreateStance(currentTimestamp, (ushort)actorIndex, currentStance));
                            }
                        }

                        // Lean delta check
                        if (client.player.animator != null)
                        {
                            byte currentLean = (byte)client.player.animator.lean;
                            if (!m_LastLean.TryGetValue(steamId, out var lastLean) || lastLean != currentLean)
                            {
                                m_LastLean[steamId] = currentLean;
                                m_ActiveClip.Events.Add(ReplayEvent.CreateLean(currentTimestamp, (ushort)actorIndex, currentLean));
                            }
                        }
                    }

                    m_ActiveClip.Ticks.Add(new ReplayTick(currentTimestamp, samples.ToArray()));
                }
            }
            catch (OperationCanceledException)
            {
                // Normal cancellation on stop
            }
            catch (Exception ex)
            {
                m_Logger.LogError(ex, "Error in clip recording loop");
            }
        }

        private void SubscribeGlobalEvents()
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

        private void UnsubscribeGlobalEvents()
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

        private void SubscribePlayerEvents(Player player)
        {
            if (player == null || player.channel == null || player.channel.owner == null) return;
            ulong steamId = player.channel.owner.playerID.steamID.m_SteamID;

            if (player.life != null)
            {
                player.life.onHurt += (p, damage, force, cause, limb, killer) =>
                {
                    if (m_ActiveClip == null) return;
                    int idx = m_ActiveClip.FindActorIndex(steamId);
                    if (idx >= 0)
                    {
                        float ts = Time.realtimeSinceStartup - m_StartTime;
                        m_ActiveClip.Events.Add(ReplayEvent.CreateDamaged(ts, (ushort)idx, damage, force));
                    }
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
            if (m_ActiveClip == null || clothing?.player?.channel?.owner == null) return;

            // CRITICAL: Do NOT record death-induced clothing strip!
            if (clothing.player.life != null && clothing.player.life.isDead) return;

            ulong steamId = clothing.player.channel.owner.playerID.steamID.m_SteamID;
            int idx = m_ActiveClip.FindActorIndex(steamId);
            if (idx < 0) return;

            float ts = Time.realtimeSinceStartup - m_StartTime;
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

            m_ActiveClip.Events.Add(ReplayEvent.CreateClothing(ts, (ushort)idx, slot, guid, quality, state));
        }

        private void HandleUseableChanged(PlayerEquipment equipment)
        {
            if (m_ActiveClip == null || equipment?.player?.channel?.owner == null) return;

            // CRITICAL: Do NOT record death-induced dequips!
            if (equipment.player.life != null && equipment.player.life.isDead) return;

            ulong steamId = equipment.player.channel.owner.playerID.steamID.m_SteamID;
            int idx = m_ActiveClip.FindActorIndex(steamId);
            if (idx < 0) return;

            float ts = Time.realtimeSinceStartup - m_StartTime;
            var asset = equipment.asset ?? (equipment.itemID != 0 ? Assets.find(EAssetType.ITEM, equipment.itemID) as ItemAsset : null);
            if (asset != null)
            {
                m_ActiveClip.Events.Add(ReplayEvent.CreateEquip(
                    ts,
                    (ushort)idx,
                    equipment.equippedPage,
                    equipment.equipped_x,
                    equipment.equipped_y,
                    asset.GUID,
                    equipment.quality,
                    equipment.state));
            }
            else
            {
                m_ActiveClip.Events.Add(ReplayEvent.CreateDequip(ts, (ushort)idx));
            }
        }

        private void HandleGunFired(UseableGun gun)
        {
            if (m_ActiveClip == null || gun?.player?.channel?.owner == null) return;
            ulong steamId = gun.player.channel.owner.playerID.steamID.m_SteamID;
            int idx = m_ActiveClip.FindActorIndex(steamId);
            if (idx >= 0)
            {
                float ts = Time.realtimeSinceStartup - m_StartTime;
                m_ActiveClip.Events.Add(ReplayEvent.CreateGunShoot(ts, (ushort)idx));
            }
        }

        private void HandleBulletSpawned(UseableGun gun, BulletInfo bullet)
        {
            if (m_ActiveClip == null || gun?.player?.channel?.owner == null) return;
            ulong steamId = gun.player.channel.owner.playerID.steamID.m_SteamID;
            int idx = m_ActiveClip.FindActorIndex(steamId);
            if (idx >= 0)
            {
                float ts = Time.realtimeSinceStartup - m_StartTime;
                Vector3 dir = gun.player.look != null && gun.player.look.aim != null ? gun.player.look.aim.forward : gun.player.transform.forward;
                m_ActiveClip.Events.Add(ReplayEvent.CreateGunProject(ts, (ushort)idx, bullet.origin, dir, 0, 0));
            }
        }

        private void HandleReloading(UseableGun gun)
        {
            if (m_ActiveClip == null || gun?.player?.channel?.owner == null) return;
            ulong steamId = gun.player.channel.owner.playerID.steamID.m_SteamID;
            int idx = m_ActiveClip.FindActorIndex(steamId);
            if (idx >= 0)
            {
                float ts = Time.realtimeSinceStartup - m_StartTime;
                m_ActiveClip.Events.Add(ReplayEvent.CreateGunReload(ts, (ushort)idx, false));
            }
        }

        private void HandleAimStarted(UseableGun gun)
        {
            if (m_ActiveClip == null || gun?.player?.channel?.owner == null) return;
            ulong steamId = gun.player.channel.owner.playerID.steamID.m_SteamID;
            int idx = m_ActiveClip.FindActorIndex(steamId);
            if (idx >= 0)
            {
                float ts = Time.realtimeSinceStartup - m_StartTime;
                m_ActiveClip.Events.Add(ReplayEvent.CreateGunAim(ts, (ushort)idx, true));
            }
        }

        private void HandleAimStopped(UseableGun gun)
        {
            if (m_ActiveClip == null || gun?.player?.channel?.owner == null) return;
            ulong steamId = gun.player.channel.owner.playerID.steamID.m_SteamID;
            int idx = m_ActiveClip.FindActorIndex(steamId);
            if (idx >= 0)
            {
                float ts = Time.realtimeSinceStartup - m_StartTime;
                m_ActiveClip.Events.Add(ReplayEvent.CreateGunAim(ts, (ushort)idx, false));
            }
        }

        private void HandleGestureChanged(PlayerAnimator animator, EPlayerGesture gesture)
        {
            if (m_ActiveClip == null || animator?.player?.channel?.owner == null) return;
            ulong steamId = animator.player.channel.owner.playerID.steamID.m_SteamID;
            int idx = m_ActiveClip.FindActorIndex(steamId);
            if (idx >= 0)
            {
                float ts = Time.realtimeSinceStartup - m_StartTime;
                m_ActiveClip.Events.Add(ReplayEvent.CreateGesture(ts, (ushort)idx, gesture));
            }
        }

        private void HandlePlayerDied(PlayerLife sender, EDeathCause cause, ELimb limb, Steamworks.CSteamID instigator)
        {
            if (m_ActiveClip == null || sender?.player?.channel?.owner == null) return;
            ulong steamId = sender.player.channel.owner.playerID.steamID.m_SteamID;
            int idx = m_ActiveClip.FindActorIndex(steamId);
            if (idx >= 0)
            {
                float ts = Time.realtimeSinceStartup - m_StartTime;
                Vector3 ragdoll = sender.ragdoll;
                m_ActiveClip.Events.Add(ReplayEvent.CreateDied(ts, (ushort)idx, ragdoll, ERagdollEffect.NONE));
            }
        }

        private void HandlePlayerRevived(PlayerLife sender)
        {
            if (m_ActiveClip == null || sender?.player?.channel?.owner == null) return;
            ulong steamId = sender.player.channel.owner.playerID.steamID.m_SteamID;
            int idx = m_ActiveClip.FindActorIndex(steamId);
            if (idx >= 0)
            {
                float ts = Time.realtimeSinceStartup - m_StartTime;
                Vector3 pos = sender.player.transform.position;
                byte angle = MeasurementTool.angleToByte(sender.player.transform.rotation.eulerAngles.y);
                m_ActiveClip.Events.Add(ReplayEvent.CreateRevived(ts, (ushort)idx, pos, angle));
            }
        }

        public void Dispose()
        {
            StopRecording();
        }
    }
}
