using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Logging;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using SDG.NetTransport;
using SDG.Unturned;
using Steamworks;
using UnturnedReplay.Models;
using UnturnedReplay.Network;
using UnturnedReplay.Playback;
using UnturnedReplay.Recording;
using UnityEngine;

namespace UnturnedReplay.Commands
{
    [Command("replay")]
    [CommandDescription("Server replay and ghost actor management")]
    [CommandSyntax("<testghost|start|stop|play|pause|speed|seek|save|load|list>")]
    public class ReplayCommand : UnturnedCommand
    {
        private readonly ILogger<ReplayCommand> m_Logger;
        private readonly IClipRecorderService m_ClipRecorder;
        private readonly IReplayPlaybackManager m_PlaybackManager;

        public ReplayCommand(
            ILogger<ReplayCommand> logger,
            IClipRecorderService clipRecorder,
            IReplayPlaybackManager playbackManager,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_Logger = logger;
            m_ClipRecorder = clipRecorder;
            m_PlaybackManager = playbackManager;
        }

        protected override async UniTask OnExecuteAsync()
        {
            if (Context.Parameters.Count == 0)
            {
                throw new CommandWrongUsageException(Context);
            }

            string subCommand = Context.Parameters[0].ToLower();

            switch (subCommand)
            {
                case "testghost":
                    await HandleTestGhost();
                    break;

                case "start":
                    await HandleStart();
                    break;

                case "stop":
                    await HandleStop();
                    break;

                case "play":
                    await HandlePlay();
                    break;

                case "pause":
                    await HandlePause();
                    break;

                case "speed":
                    await HandleSpeed();
                    break;

                case "seek":
                    await HandleSeek();
                    break;

                case "save":
                    await HandleSave();
                    break;

                case "load":
                    await HandleLoad();
                    break;

                case "list":
                    await HandleList();
                    break;

                default:
                    await Context.Actor.PrintMessageAsync($"<color=red>[UnturnedReplay]</color> Unknown sub-command: {subCommand}. Use: testghost, start, stop, play, pause, speed, seek, save, load, list");
                    break;
            }
        }

        private async UniTask HandleStart()
        {
            string clipName = Context.Parameters.Count > 1 ? Context.Parameters[1] : "";
            if (m_ClipRecorder.StartRecording(clipName, out string error))
            {
                await Context.Actor.PrintMessageAsync($"<color=green>[UnturnedReplay]</color> Started recording replay clip: {(string.IsNullOrEmpty(clipName) ? "Default" : clipName)}");
            }
            else
            {
                await Context.Actor.PrintMessageAsync($"<color=red>[UnturnedReplay]</color> Failed to start recording: {error}");
            }
        }

        private async UniTask HandleStop()
        {
            if (Context.Actor is UnturnedUser user)
            {
                ulong steamId = user.Player.SteamPlayer.playerID.steamID.m_SteamID;
                if (m_PlaybackManager.StopSession(steamId))
                {
                    await Context.Actor.PrintMessageAsync("<color=green>[UnturnedReplay]</color> Playback session stopped.");
                    return;
                }
            }

            if (m_ClipRecorder.IsRecording)
            {
                var clip = m_ClipRecorder.StopRecording();
                if (clip != null)
                {
                    await Context.Actor.PrintMessageAsync($"<color=green>[UnturnedReplay]</color> Recording stopped! Clip: <b>{clip.Name}</b> | Duration: {clip.Duration:F1}s | Actors: {clip.Actors.Count} | Ticks: {clip.Ticks.Count} | Events: {clip.Events.Count}");
                }
                return;
            }

            await Context.Actor.PrintMessageAsync("<color=yellow>[UnturnedReplay]</color> No active recording or playback session found.");
        }

        private async UniTask HandlePlay()
        {
            if (Context.Actor is not UnturnedUser user)
            {
                await Context.Actor.PrintMessageAsync("Playback can only be initiated by in-game players.");
                return;
            }

            ReplayClip? clip = null;

            if (Context.Parameters.Count > 1)
            {
                string name = Context.Parameters[1];
                string filePath = GetReplayFilePath(name);
                if (File.Exists(filePath))
                {
                    try
                    {
                        clip = ReplaySerializer.LoadFromFile(filePath);
                    }
                    catch (Exception ex)
                    {
                        await Context.Actor.PrintMessageAsync($"<color=red>[UnturnedReplay]</color> Failed to load file: {ex.Message}");
                        return;
                    }
                }
                else
                {
                    await Context.Actor.PrintMessageAsync($"<color=red>[UnturnedReplay]</color> File '{name}.ureplay' not found.");
                    return;
                }
            }
            else
            {
                clip = m_ClipRecorder.LastRecordedClip;
            }

            if (clip == null)
            {
                await Context.Actor.PrintMessageAsync("<color=yellow>[UnturnedReplay]</color> No recorded clip available in memory. Use /replay record first or /replay play <name>.");
                return;
            }

            if (m_PlaybackManager.PlayClip(user.Player.SteamPlayer, clip, out string error))
            {
                await Context.Actor.PrintMessageAsync($"<color=green>[UnturnedReplay]</color> Playing clip <b>{clip.Name}</b> ({clip.Duration:F1}s, {clip.Actors.Count} actors)... Use /replay pause, speed, seek, stop.");
            }
            else
            {
                await Context.Actor.PrintMessageAsync($"<color=red>[UnturnedReplay]</color> Failed to play clip: {error}");
            }
        }

        private async UniTask HandlePause()
        {
            if (Context.Actor is not UnturnedUser user) return;
            ulong steamId = user.Player.SteamPlayer.playerID.steamID.m_SteamID;

            if (m_PlaybackManager.TogglePause(steamId, out bool isPaused))
            {
                await Context.Actor.PrintMessageAsync($"<color=yellow>[UnturnedReplay]</color> Playback {(isPaused ? "PAUSED" : "RESUMED")}.");
            }
            else
            {
                await Context.Actor.PrintMessageAsync("<color=yellow>[UnturnedReplay]</color> You have no active playback session.");
            }
        }

        private async UniTask HandleSpeed()
        {
            if (Context.Actor is not UnturnedUser user) return;
            if (Context.Parameters.Count < 2 || !float.TryParse(Context.Parameters[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float speed))
            {
                await Context.Actor.PrintMessageAsync("Usage: /replay speed <0.25|0.5|1|2>");
                return;
            }

            ulong steamId = user.Player.SteamPlayer.playerID.steamID.m_SteamID;
            if (m_PlaybackManager.SetSpeed(steamId, speed))
            {
                await Context.Actor.PrintMessageAsync($"<color=green>[UnturnedReplay]</color> Playback speed set to {speed:F2}x.");
            }
            else
            {
                await Context.Actor.PrintMessageAsync("<color=yellow>[UnturnedReplay]</color> You have no active playback session.");
            }
        }

        private async UniTask HandleSeek()
        {
            if (Context.Actor is not UnturnedUser user) return;
            if (Context.Parameters.Count < 2 || !float.TryParse(Context.Parameters[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float targetTime))
            {
                await Context.Actor.PrintMessageAsync("Usage: /replay seek <seconds>");
                return;
            }

            ulong steamId = user.Player.SteamPlayer.playerID.steamID.m_SteamID;
            if (m_PlaybackManager.Seek(steamId, targetTime))
            {
                await Context.Actor.PrintMessageAsync($"<color=green>[UnturnedReplay]</color> Seeked playback to {targetTime:F1}s.");
            }
            else
            {
                await Context.Actor.PrintMessageAsync("<color=yellow>[UnturnedReplay]</color> You have no active playback session.");
            }
        }

        private async UniTask HandleSave()
        {
            if (Context.Parameters.Count < 2)
            {
                await Context.Actor.PrintMessageAsync("Usage: /replay save <name>");
                return;
            }

            string name = Context.Parameters[1];
            var clip = m_ClipRecorder.LastRecordedClip;
            if (clip == null)
            {
                await Context.Actor.PrintMessageAsync("<color=yellow>[UnturnedReplay]</color> No clip in memory to save. Record one first with /replay start & /replay stop.");
                return;
            }

            try
            {
                string filePath = GetReplayFilePath(name);
                clip.Name = name;
                ReplaySerializer.SaveToFile(clip, filePath);
                long bytes = new FileInfo(filePath).Length;
                await Context.Actor.PrintMessageAsync($"<color=green>[UnturnedReplay]</color> Saved replay as <b>{name}.ureplay</b> ({bytes / 1024} KB).");
            }
            catch (Exception ex)
            {
                await Context.Actor.PrintMessageAsync($"<color=red>[UnturnedReplay]</color> Error saving replay: {ex.Message}");
            }
        }

        private async UniTask HandleLoad()
        {
            if (Context.Parameters.Count < 2)
            {
                await Context.Actor.PrintMessageAsync("Usage: /replay load <name>");
                return;
            }

            string name = Context.Parameters[1];
            string filePath = GetReplayFilePath(name);

            if (!File.Exists(filePath))
            {
                await Context.Actor.PrintMessageAsync($"<color=red>[UnturnedReplay]</color> File '{name}.ureplay' does not exist.");
                return;
            }

            try
            {
                var clip = ReplaySerializer.LoadFromFile(filePath);
                await Context.Actor.PrintMessageAsync($"<color=green>[UnturnedReplay]</color> Loaded replay '{clip.Name}' ({clip.Duration:F1}s, {clip.Actors.Count} actors, {clip.Ticks.Count} ticks). Type /replay play to view.");
            }
            catch (Exception ex)
            {
                await Context.Actor.PrintMessageAsync($"<color=red>[UnturnedReplay]</color> Error loading replay: {ex.Message}");
            }
        }

        private async UniTask HandleList()
        {
            string replaysDir = UnturnedReplayPlugin.Instance?.ReplaysDirectory ?? Path.Combine(Directory.GetCurrentDirectory(), "Replays");
            if (!Directory.Exists(replaysDir))
            {
                await Context.Actor.PrintMessageAsync("<color=yellow>[UnturnedReplay]</color> No replays directory found.");
                return;
            }

            string[] files = Directory.GetFiles(replaysDir, "*.ureplay");
            if (files.Length == 0)
            {
                await Context.Actor.PrintMessageAsync("<color=yellow>[UnturnedReplay]</color> No saved replays found.");
                return;
            }

            await Context.Actor.PrintMessageAsync($"<color=green>[UnturnedReplay]</color> Saved replays ({files.Length}):");
            foreach (var f in files)
            {
                var fi = new FileInfo(f);
                string baseName = Path.GetFileNameWithoutExtension(f);
                await Context.Actor.PrintMessageAsync($" - <b>{baseName}</b> ({fi.Length / 1024} KB, modified {fi.LastWriteTime:yyyy-MM-dd HH:mm})");
            }
        }

        private static string GetReplayFilePath(string name)
        {
            string baseDir = UnturnedReplayPlugin.Instance?.ReplaysDirectory ?? Path.Combine(Directory.GetCurrentDirectory(), "Replays");
            if (!name.EndsWith(".ureplay", StringComparison.OrdinalIgnoreCase))
            {
                name += ".ureplay";
            }
            return Path.Combine(baseDir, name);
        }

        private async UniTask HandleTestGhost()
        {
            if (Context.Actor is not UnturnedUser user)
            {
                await Context.Actor.PrintMessageAsync("This command can only be used by in-game players.");
                return;
            }

            await UniTask.SwitchToMainThread();

            var steamPlayer = user.Player.SteamPlayer;
            var player = user.Player.Player;
            if (steamPlayer == null || player == null) return;

            var viewerConn = steamPlayer.transportConnection;
            if (viewerConn == null) return;

            await Context.Actor.PrintMessageAsync("<color=green>[UnturnedReplay]</color> Spawning test ghost actor for 10 seconds...");

            var usedChannels = new HashSet<byte>();
            foreach (var client in Provider.clients)
            {
                usedChannels.Add((byte)client.channel);
            }
            byte channelId = 254;
            while (usedChannels.Contains(channelId) && channelId > 1)
            {
                channelId--;
            }

            NetId baseId = NetIdBlockPool.ClaimBlock();
            ulong fakeIdVal = 76561199000000000UL + (ulong)baseId.id;
            if (fakeIdVal == steamPlayer.playerID.steamID.m_SteamID)
            {
                fakeIdVal += 999UL;
            }
            var fakeSteamId = new CSteamID(fakeIdVal);

            var ghostHandle = new GhostActorNetHandle(baseId, channelId, fakeSteamId);

            var profile = ReplayActorProfile.CreateFromPlayer(steamPlayer);
            profile.PlayerName = $"Ghost_{steamPlayer.playerID.playerName}";
            profile.CharacterName = profile.PlayerName;

            Vector3 startPos = player.transform.position + player.transform.forward * 5f;
            byte initialYaw = MeasurementTool.angleToByte(player.transform.rotation.eulerAngles.y + 180f);

            RunTestGhostSequence(viewerConn, ghostHandle, profile, startPos, initialYaw, player.transform.right).Forget();
        }

        private async UniTaskVoid RunTestGhostSequence(
            ITransportConnection viewerConn,
            GhostActorNetHandle ghost,
            ReplayActorProfile profile,
            Vector3 startPos,
            byte initialYaw,
            Vector3 walkDirection)
        {
            try
            {
                await UniTask.SwitchToMainThread();

                ReplayPacketSender.SendSpawnGhost(viewerConn, ghost, profile, startPos, initialYaw);
                ReplayPacketSender.SendInitialProfileState(viewerConn, ghost, profile);
                ReplayPacketSender.SendGhostStates(viewerConn, new[] { (ghost.ChannelId, startPos, (byte)90, initialYaw) });

                ItemAsset? rifleAsset = Assets.find(EAssetType.ITEM, 363) as ItemAsset
                                     ?? Assets.find(EAssetType.ITEM, 122) as ItemAsset;
                if (rifleAsset != null)
                {
                    NetId useableId = NetIdBlockPool.ClaimUseableId();
                    byte[] state = rifleAsset.getState(false);
                    ReplayPacketSender.SendEquip(viewerConn, ghost, 0, 0, 0, rifleAsset.GUID, 100, state, useableId);
                }

                // 1 second standing preview
                await UniTask.Delay(1000);

                // Walking preview (5 meters sideways)
                int steps = 50;
                for (int i = 0; i <= steps; i++)
                {
                    float t = (float)i / steps;
                    Vector3 currentPos = startPos + walkDirection * (t * 5f);
                    ReplayPacketSender.SendGhostStates(viewerConn, new[] { (ghost.ChannelId, currentPos, (byte)90, initialYaw) });
                    await UniTask.Delay(50);
                }

                Vector3 endPos = startPos + walkDirection * 5f;

                // Firing preview
                for (int shot = 0; shot < 3; shot++)
                {
                    ReplayPacketSender.SendPlayShoot(viewerConn, ghost);
                    await UniTask.Delay(300);
                }

                // Crouch stance preview
                ReplayPacketSender.SendStance(viewerConn, ghost, EPlayerStance.CROUCH);
                await UniTask.Delay(600);

                // Damage flash preview
                ReplayPacketSender.SendDamaged(viewerConn, ghost, 50, -walkDirection);
                await UniTask.Delay(400);

                // Death & ragdoll preview
                ReplayPacketSender.SendDead(viewerConn, ghost, Vector3.up * 4f + walkDirection * 2f, ERagdollEffect.NONE);
                await UniTask.Delay(4000);
            }
            catch (Exception ex)
            {
                m_Logger.LogError(ex, "Exception during test ghost sequence");
            }
            finally
            {
                await UniTask.SwitchToMainThread();

                try
                {
                    ReplayPacketSender.SendDespawnGhost(viewerConn, ghost);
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
        }
    }
}
