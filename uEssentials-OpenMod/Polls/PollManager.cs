#nullable enable
using UEssentialsOpenMod.Extensions;
using Microsoft.Extensions.DependencyInjection;
using Cysharp.Threading.Tasks;
using OpenMod.Unturned.Users;
using OpenMod.API.Users;
using OpenMod.API.Ioc;
using OpenMod.Core.Helpers;
using OpenMod.API.Eventing;
using OpenMod.API.Plugins;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using UEssentialsOpenMod.Configuration;
using System.Collections.Concurrent;
using System.Threading.Tasks;
using UEssentialsOpenMod.Services;

namespace UEssentialsOpenMod.Polls
{
    [PluginServiceImplementation(Lifetime = ServiceLifetime.Singleton)]
    public class PollManager : IPollManager, IDisposable
    {
        private readonly ConcurrentDictionary<string, Poll> m_ActivePolls;
        private readonly IConfiguration m_Configuration;
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;
        private readonly ILogger<PollManager> m_Logger;
        private readonly IUnturnedUserDirectory m_UnturnedUserDirectory;
        private readonly IHintService m_HintService;

        public PollManager(
            IConfiguration configuration,
            IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer,
            ILogger<PollManager> logger,
            IUnturnedUserDirectory unturnedUserDirectory,
            IHintService hintService)
        {
            m_Configuration = configuration;
            m_StringLocalizer = stringLocalizer;
            m_Logger = logger;
            m_UnturnedUserDirectory = unturnedUserDirectory;
            m_HintService = hintService;
            m_ActivePolls = new ConcurrentDictionary<string, Poll>(StringComparer.OrdinalIgnoreCase);
        }

        public bool StartPoll(string name, string description, ulong creatorId, int duration)
        {
            if (m_ActivePolls.ContainsKey(name))
            {
                return false; // Poll with this name already exists
            }

            var poll = new Poll(name, description, creatorId, duration);
            if (!m_ActivePolls.TryAdd(name, poll))
            {
                return false;
            }

            m_Logger.LogInformation($"Poll '{name}' started by {creatorId} for {duration} seconds.");

            // Schedule poll to stop after duration
            if (duration > 0)
            {
                UniTask.Void(async () =>
                {
                    await UniTask.Delay(TimeSpan.FromSeconds(duration));
                    StopPoll(name);
                });
            }

            // Implement periodic running message if enabled in config
            var config = m_Configuration.Get<UEssentialsConfiguration>();
            var pollSettings = config?.Polls; // Fixed from PollSettings to Polls based on UEssentialsConfiguration.cs
            if (pollSettings != null && pollSettings.EnablePollRunningMessage)
            {
                UniTask.Void(async () =>
                {
                    while (m_ActivePolls.ContainsKey(name)) // Continue as long as the poll is active
                    {
                        await UniTask.Delay(TimeSpan.FromSeconds(pollSettings.PollRunningMessageCooldown));
                        if (!m_ActivePolls.ContainsKey(name)) // Check again after delay
                        {
                            break;
                        }

                        var message = m_StringLocalizer[
                            "POLL_RUNNING_MESSAGE",
                            poll.Name,
                            poll.Description,
                            poll.YesVotes,
                            poll.NoVotes
                        ];

                        if (m_HintService != null)
                        {
                            await m_HintService.BroadcastHintAsync(message);
                        }
                        else
                        {
                            foreach (var player in m_UnturnedUserDirectory.GetOnlineUsers())
                            {
                                await player.PrintMessageAsync(message);
                            }
                        }
                    }
                });
            }

            return true;
        }

        public bool StopPoll(string name)
        {
            if (m_ActivePolls.TryRemove(name, out var poll))
            {
                m_Logger.LogInformation($"Poll '{name}' stopped. Yes: {poll.YesVotes}, No: {poll.NoVotes}");

                UniTask.Void(async () =>
                {
                    var message = m_StringLocalizer["POLL_STOPPED", poll.Name, poll.YesVotes, poll.NoVotes];
                    if (m_HintService != null)
                    {
                        await m_HintService.BroadcastHintAsync(message);
                    }
                    else
                    {
                        foreach (var player in m_UnturnedUserDirectory.GetOnlineUsers())
                        {
                            await player.PrintMessageAsync(message);
                        }
                    }
                });

                return true;
            }
            return false;
        }

        public Poll? GetPoll(string name)
        {
            m_ActivePolls.TryGetValue(name, out var poll);
            return poll;
        }

        public bool TryVote(string pollName, ulong voterId, bool isYesVote)
        {
            if (m_ActivePolls.TryGetValue(pollName, out var poll))
            {
                return poll.TryVote(voterId, isYesVote);
            }
            return false;
        }

        public IEnumerable<Poll> GetActivePolls()
        {
            return m_ActivePolls.Values;
        }

        public void Dispose()
        {
            m_ActivePolls.Clear();
        }
    }
}

