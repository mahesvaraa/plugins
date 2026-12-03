using System;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Logging;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using UnturnedReplay.Playback;
using UnturnedReplay.Recording;

namespace UnturnedReplay.Commands
{
    [Command("killcam")]
    [CommandDescription("Plays back your last death replay")]
    public class KillcamCommand : UnturnedCommand
    {
        private readonly ILogger<KillcamCommand> m_Logger;
        private readonly IKillcamService m_KillcamService;
        private readonly IReplayPlaybackManager m_PlaybackManager;

        public KillcamCommand(
            ILogger<KillcamCommand> logger,
            IKillcamService killcamService,
            IReplayPlaybackManager playbackManager,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_Logger = logger;
            m_KillcamService = killcamService;
            m_PlaybackManager = playbackManager;
        }

        protected override async UniTask OnExecuteAsync()
        {
            if (Context.Actor is not UnturnedUser user)
            {
                await Context.Actor.PrintMessageAsync("This command can only be used by players.");
                return;
            }

            ulong steamId = user.Player.SteamPlayer.playerID.steamID.m_SteamID;

            var clip = await m_KillcamService.GetKillcamAsync(steamId);
            if (clip == null)
            {
                await Context.Actor.PrintMessageAsync("<color=yellow>[Killcam]</color> No recent death replay available or replay has expired (60s limit).");
                return;
            }

            if (m_PlaybackManager.PlayClip(user.Player.SteamPlayer, clip, out string error))
            {
                await Context.Actor.PrintMessageAsync($"<color=green>[Killcam]</color> Playing death replay ({clip.Duration:F1}s, {clip.Actors.Count} actors)... Type <color=yellow>/replay stop</color> to exit early.");
            }
            else
            {
                await Context.Actor.PrintMessageAsync($"<color=red>[Killcam]</color> Failed to play replay: {error}");
            }
        }
    }
}
