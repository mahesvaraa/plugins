using UEssentialsOpenMod.Extensions;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Localization;
using OpenMod.API.Commands;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using System;
using System.Linq;
using OpenMod.Core.Permissions;
using UEssentialsOpenMod.Polls;

namespace UEssentialsOpenMod.Polls.Commands
{
    [Command("poll")]
    [CommandAlias("p")]
    [CommandDescription("Manages polls.")]
    [CommandActor(typeof(UnturnedUser))]
    [RegisterCommandPermission("poll.start")]
    [RegisterCommandPermission("poll.stop")]
    [RegisterCommandPermission("poll.vote")]
    [RegisterCommandPermission("poll.list")]
    [RegisterCommandPermission("poll.info")]
    public class CommandPoll : UnturnedCommand
    {
        private readonly PollManager m_PollManager;
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;
        private readonly IConfiguration m_Configuration;

        public CommandPoll(
            PollManager pollManager,
            IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer,
            IConfiguration configuration,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_PollManager = pollManager;
            m_StringLocalizer = stringLocalizer;
            m_Configuration = configuration;
        }

        protected override async UniTask OnExecuteAsync()
        {
            await UniTask.SwitchToMainThread();
            if (Context.Parameters.Length == 0)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["POLL_HELP"]);
                return;
            }

            var subCommand = Context.Parameters[0].ToLowerInvariant();

            switch (subCommand)
            {
                case "start":
                    await HandleStartCommand();
                    break;
                case "stop":
                    await HandleStopCommand();
                    break;
                case "vote":
                    await HandleVoteCommand();
                    break;
                case "v":
                    await HandleVoteCommand();
                    break;
                case "list":
                    await HandleListCommand();
                    break;
                case "info":
                    await HandleInfoCommand();
                    break;
                default:
                    // If the first parameter is not a sub-command, maybe it's a vote for the only active poll?
                    var activePolls = m_PollManager.GetActivePolls().ToList();
                    if (activePolls.Count == 1 && (subCommand == "yes" || subCommand == "y" || subCommand == "no" || subCommand == "n"))
                    {
                        await HandleVoteShortcut(activePolls[0].Name, subCommand);
                    }
                    else
                    {
                        await Context.Actor.PrintHintAsync(m_StringLocalizer["POLL_UNKNOWN_COMMAND", subCommand]);
                    }
                    break;
            }
        }

        private async UniTask HandleVoteShortcut(string pollName, string voteString)
        {
            await CheckPermissionAsync("poll.vote");

            bool isYesVote;
            if (voteString == "yes" || voteString == "y")
            {
                isYesVote = true;
            }
            else
            {
                isYesVote = false;
            }

            var unturnedUser = (UnturnedUser)Context.Actor;
            if (m_PollManager.TryVote(pollName, unturnedUser.SteamId.m_SteamID, isYesVote))
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["POLL_VOTED", pollName, voteString]);
            }
            else
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["POLL_VOTE_FAILED", pollName]);
            }
        }

        private async UniTask HandleStartCommand()
        {            await CheckPermissionAsync("poll.start");

            if (Context.Parameters.Length < 4)
            {                await Context.Actor.PrintHintAsync(m_StringLocalizer["POLL_START_USAGE"]);
                return;
            }

            var pollName = Context.Parameters[1];
            var durationString = Context.Parameters[2];
            var description = string.Join(" ", Context.Parameters.ToArray()[3..]);

            if (!int.TryParse(durationString, out var duration))
            {                await Context.Actor.PrintHintAsync(m_StringLocalizer["POLL_INVALID_DURATION"]);
                return;
            }

            var unturnedUser = (UnturnedUser)Context.Actor;
            if (m_PollManager.StartPoll(pollName, description, unturnedUser.SteamId.m_SteamID, duration))
            {                await Context.Actor.PrintHintAsync(m_StringLocalizer["POLL_STARTED", pollName, description, duration]);
            }
            else
            {                await Context.Actor.PrintHintAsync(m_StringLocalizer["POLL_ALREADY_EXISTS", pollName]);
            }
        }

        private async UniTask HandleStopCommand()
        {            await CheckPermissionAsync("poll.stop");

            if (Context.Parameters.Length < 2)
            {                await Context.Actor.PrintHintAsync(m_StringLocalizer["POLL_STOP_USAGE"]);
                return;
            }

            var pollName = Context.Parameters[1];

            if (m_PollManager.StopPoll(pollName))
            {
                // The broadcast is now handled in PollManager.StopPoll
            }
            else
            {                await Context.Actor.PrintHintAsync(m_StringLocalizer["POLL_NOT_FOUND", pollName]);
            }
        }

        private async UniTask HandleVoteCommand()
        {            await CheckPermissionAsync("poll.vote");

            if (Context.Parameters.Length < 3)
            {                await Context.Actor.PrintHintAsync(m_StringLocalizer["POLL_VOTE_USAGE"]);
                return;
            }

            var pollName = Context.Parameters[1];
            var voteString = Context.Parameters[2].ToLowerInvariant();
            bool isYesVote;

            if (voteString == "yes" || voteString == "y")
            {                isYesVote = true;
            }
            else if (voteString == "no" || voteString == "n")
            {                isYesVote = false;
            }
            else
            {                await Context.Actor.PrintHintAsync(m_StringLocalizer["POLL_INVALID_VOTE"]);
                return;
            }

            var unturnedUser = (UnturnedUser)Context.Actor;
            if (m_PollManager.TryVote(pollName, unturnedUser.SteamId.m_SteamID, isYesVote))
            {                await Context.Actor.PrintHintAsync(m_StringLocalizer["POLL_VOTED", pollName, voteString]);
            }
            else
            {                await Context.Actor.PrintHintAsync(m_StringLocalizer["POLL_VOTE_FAILED", pollName]);
            }
        }

        private async UniTask HandleListCommand()
        {            await CheckPermissionAsync("poll.list");

            var activePolls = m_PollManager.GetActivePolls();
            var pollList = string.Empty;

            foreach (var poll in activePolls)
            {                pollList += m_StringLocalizer["POLL_LIST_ITEM", poll.Name, poll.Description] + Environment.NewLine;
            }

            if (string.IsNullOrEmpty(pollList))
            {                await Context.Actor.PrintHintAsync(m_StringLocalizer["POLL_NO_ACTIVE_POLLS"]);
            }
            else
            {                await Context.Actor.PrintHintAsync(m_StringLocalizer["POLL_ACTIVE_POLLS_HEADER"].Value + Environment.NewLine + pollList);
            }
        }

        private async UniTask HandleInfoCommand()
        {            await CheckPermissionAsync("poll.info");

            if (Context.Parameters.Length < 2)
            {                await Context.Actor.PrintHintAsync(m_StringLocalizer["POLL_INFO_USAGE"]);
                return;
            }

            var pollName = Context.Parameters[1];
            var poll = m_PollManager.GetPoll(pollName);

            if (poll == null)
            {                await Context.Actor.PrintHintAsync(m_StringLocalizer["POLL_NOT_FOUND", pollName]);
                return;
            }

            await Context.Actor.PrintHintAsync(m_StringLocalizer["POLL_INFO", poll.Name, poll.Description, poll.YesVotes, poll.NoVotes, poll.Duration]);
        }
    }
}


