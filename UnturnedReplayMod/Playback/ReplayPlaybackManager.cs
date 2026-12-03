using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Logging;
using OpenMod.API.Ioc;
using SDG.Unturned;
using UnturnedReplay.Models;

namespace UnturnedReplay.Playback
{
    [Service]
    public interface IReplayPlaybackManager
    {
        bool PlayClip(SteamPlayer viewer, ReplayClip clip, out string error);
        bool StopSession(ulong viewerSteamId);
        bool TogglePause(ulong viewerSteamId, out bool isPaused);
        bool SetSpeed(ulong viewerSteamId, float speed);
        bool Seek(ulong viewerSteamId, float targetTime);
        ReplaySession? GetSession(ulong viewerSteamId);
    }

    [PluginServiceImplementation(Lifetime = Microsoft.Extensions.DependencyInjection.ServiceLifetime.Singleton)]
    public class ReplayPlaybackManager : IReplayPlaybackManager, IDisposable
    {
        private readonly ILogger<ReplayPlaybackManager> m_Logger;
        private readonly Dictionary<ulong, ReplaySession> m_ActiveSessions = new();

        public ReplayPlaybackManager(ILogger<ReplayPlaybackManager> logger)
        {
            m_Logger = logger;
            Provider.onEnemyDisconnected += HandleEnemyDisconnected;
        }

        public bool PlayClip(SteamPlayer viewer, ReplayClip clip, out string error)
        {
            if (viewer?.player == null || viewer.transportConnection == null)
            {
                error = "Viewer is invalid or not connected.";
                return false;
            }

            if (clip.Ticks.Count == 0)
            {
                error = "Replay clip contains no recorded frames.";
                return false;
            }

            ulong steamId = viewer.playerID.steamID.m_SteamID;

            // Stop existing session for this viewer if any
            StopSession(steamId);

            var session = new ReplaySession(clip, viewer, m_Logger);
            session.OnSessionEnded += s =>
            {
                m_ActiveSessions.Remove(s.Viewer.playerID.steamID.m_SteamID);
            };

            m_ActiveSessions[steamId] = session;
            session.StartAsync().Forget();

            error = string.Empty;
            m_Logger.LogInformation($"Started playback of clip '{clip.Name}' for viewer {viewer.playerID.playerName} ({steamId}).");
            return true;
        }

        public bool StopSession(ulong viewerSteamId)
        {
            if (m_ActiveSessions.TryGetValue(viewerSteamId, out var session))
            {
                m_ActiveSessions.Remove(viewerSteamId);
                session.Stop();
                return true;
            }
            return false;
        }

        public bool TogglePause(ulong viewerSteamId, out bool isPaused)
        {
            if (m_ActiveSessions.TryGetValue(viewerSteamId, out var session))
            {
                session.IsPaused = !session.IsPaused;
                isPaused = session.IsPaused;
                return true;
            }

            isPaused = false;
            return false;
        }

        public bool SetSpeed(ulong viewerSteamId, float speed)
        {
            if (m_ActiveSessions.TryGetValue(viewerSteamId, out var session))
            {
                session.PlaybackSpeed = UnityEngine.Mathf.Clamp(speed, 0.1f, 10f);
                return true;
            }
            return false;
        }

        public bool Seek(ulong viewerSteamId, float targetTime)
        {
            if (m_ActiveSessions.TryGetValue(viewerSteamId, out var session))
            {
                session.Seek(targetTime);
                return true;
            }
            return false;
        }

        public ReplaySession? GetSession(ulong viewerSteamId)
        {
            m_ActiveSessions.TryGetValue(viewerSteamId, out var session);
            return session;
        }

        private void HandleEnemyDisconnected(SteamPlayer client)
        {
            if (client == null) return;
            ulong steamId = client.playerID.steamID.m_SteamID;
            StopSession(steamId);
            ViewerController.RemoveViewer(client.playerID.steamID);
        }

        public void Dispose()
        {
            Provider.onEnemyDisconnected -= HandleEnemyDisconnected;

            foreach (var kvp in m_ActiveSessions)
            {
                kvp.Value.Stop();
            }
            m_ActiveSessions.Clear();

            ViewerController.Shutdown();
        }
    }
}
