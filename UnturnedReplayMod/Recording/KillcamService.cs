using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using OpenMod.API.Ioc;
using SDG.Unturned;
using UnturnedReplay.Configuration;
using UnturnedReplay.Models;
using UnityEngine;

namespace UnturnedReplay.Recording
{
    [Service]
    public interface IKillcamService
    {
        bool TryGetKillcam(ulong victimSteamId, out ReplayClip clip);
        UniTask<ReplayClip?> GetKillcamAsync(ulong victimSteamId);
    }

    [PluginServiceImplementation(Lifetime = Microsoft.Extensions.DependencyInjection.ServiceLifetime.Singleton)]
    public class KillcamService : IKillcamService, IDisposable
    {
        private readonly ILogger<KillcamService> m_Logger;
        private readonly IRingBufferRecorder m_RingBuffer;
        private readonly Dictionary<ulong, (ReplayClip clip, DateTime expiresAt)> m_PendingKillcams = new();
        private readonly Dictionary<ulong, UniTaskCompletionSource<ReplayClip?>> m_PendingTasks = new();

        public KillcamService(
            ILogger<KillcamService> logger,
            IRingBufferRecorder ringBuffer)
        {
            m_Logger = logger;
            m_RingBuffer = ringBuffer;

            PlayerLife.onPlayerDied += HandlePlayerDied;
        }

        private void HandlePlayerDied(PlayerLife sender, EDeathCause cause, ELimb limb, Steamworks.CSteamID instigator)
        {
            if (sender?.player?.channel?.owner == null) return;
            if (!m_RingBuffer.IsRunning) return;

            // Ensure the death event is recorded in the ring buffer before slicing
            m_RingBuffer.RecordPlayerDied(sender, cause, limb, instigator);

            ulong victimSteamId = sender.player.channel.owner.playerID.steamID.m_SteamID;
            Vector3 deathPos = sender.player.transform.position;
            var victimOwner = sender.player.channel.owner;

            if (m_PendingTasks.TryGetValue(victimSteamId, out var oldTcs))
            {
                oldTcs.TrySetResult(null);
            }

            var tcs = new UniTaskCompletionSource<ReplayClip?>();
            m_PendingTasks[victimSteamId] = tcs;

            CaptureKillcamAfterDelayAsync(victimOwner, victimSteamId, deathPos, tcs).Forget();
        }

        private async UniTaskVoid CaptureKillcamAfterDelayAsync(
            SteamPlayer victimPlayer,
            ulong victimSteamId,
            Vector3 deathPos,
            UniTaskCompletionSource<ReplayClip?> tcs)
        {
            try
            {
                var config = UnturnedReplayPlugin.Instance?.Configuration.Get<ReplayPluginConfiguration>() ?? new ReplayPluginConfiguration();
                float postDeath = Mathf.Clamp(config.KillcamPostDeathSeconds, 1.0f, 5.0f);

                // Wait post-death seconds so the clip records the death animation, ragdoll settling, and killer reactions
                await UniTask.Delay(TimeSpan.FromSeconds(postDeath));
                await UniTask.SwitchToMainThread();

                if (!m_RingBuffer.IsRunning)
                {
                    tcs.TrySetResult(null);
                    return;
                }

                float totalDuration = config.KillcamClipDurationSeconds + postDeath;
                var clip = m_RingBuffer.SliceClip(durationSeconds: totalDuration, centerPos: deathPos, maxRadius: config.KillcamMaxDistance);
                if (clip != null && clip.Ticks.Count > 0)
                {
                    clip.Name = $"Killcam_{victimSteamId}_{DateTime.UtcNow:HHmmss}";
                    m_PendingKillcams[victimSteamId] = (clip, DateTime.UtcNow.AddSeconds(60));
                    tcs.TrySetResult(clip);

                    ChatManager.serverSendMessage(
                        "<color=yellow>[Killcam]</color> You died! Type <color=green>/killcam</color> within 60s to watch the replay.",
                        Color.white,
                        toPlayer: victimPlayer,
                        useRichTextFormatting: true);

                    m_Logger.LogInformation($"Created killcam clip for victim {victimSteamId} (Duration: {clip.Duration:F1}s, PostDeath: {postDeath:F1}s) with {clip.Actors.Count} actors and {clip.Ticks.Count} ticks.");
                }
                else
                {
                    tcs.TrySetResult(null);
                }
            }
            catch (Exception ex)
            {
                m_Logger.LogError(ex, $"Error capturing killcam for victim {victimSteamId}");
                tcs.TrySetResult(null);
            }
            finally
            {
                m_PendingTasks.Remove(victimSteamId);
            }
        }

        public bool TryGetKillcam(ulong victimSteamId, out ReplayClip clip)
        {
            var now = DateTime.UtcNow;

            if (m_PendingKillcams.TryGetValue(victimSteamId, out var entry))
            {
                if (entry.expiresAt > now)
                {
                    clip = entry.clip;
                    return true;
                }
                m_PendingKillcams.Remove(victimSteamId);
            }

            clip = null!;
            return false;
        }

        public async UniTask<ReplayClip?> GetKillcamAsync(ulong victimSteamId)
        {
            if (TryGetKillcam(victimSteamId, out var readyClip))
            {
                return readyClip;
            }

            if (m_PendingTasks.TryGetValue(victimSteamId, out var tcs))
            {
                return await tcs.Task;
            }

            return null;
        }

        public void Dispose()
        {
            PlayerLife.onPlayerDied -= HandlePlayerDied;
            foreach (var tcs in m_PendingTasks.Values)
            {
                tcs.TrySetResult(null);
            }
            m_PendingTasks.Clear();
            m_PendingKillcams.Clear();
        }
    }
}
