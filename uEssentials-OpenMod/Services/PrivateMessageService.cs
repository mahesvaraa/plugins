#nullable enable
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.DependencyInjection;
using OpenMod.API.Eventing;
using OpenMod.API.Ioc;
using OpenMod.API.Users;
using OpenMod.Core.Helpers;
using OpenMod.Unturned.Users;
using OpenMod.Unturned.Users.Events;
using UEssentialsOpenMod.Extensions;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UEssentialsOpenMod;
using Cysharp.Threading.Tasks;

namespace UEssentialsOpenMod.Services
{
    [PluginServiceImplementation(Lifetime = ServiceLifetime.Singleton)]
    public class PrivateMessageService : IPrivateMessageService
    {
        private readonly ILogger<PrivateMessageService> m_Logger;
        private readonly IConfiguration m_Configuration;
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;
        private readonly IUnturnedUserDirectory m_UnturnedUserDirectory;

        private readonly ConcurrentDictionary<string, string> m_LastSenders = new ConcurrentDictionary<string, string>();
        private readonly HashSet<string> m_Spies = new HashSet<string>();
        private readonly object m_SpyLock = new object();

        public PrivateMessageService(
            ILogger<PrivateMessageService> logger,
            IConfiguration configuration,
            IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer,
            IUnturnedUserDirectory unturnedUserDirectory,
            IEventBus eventBus,
            UEssentialsOpenModPlugin plugin)
        {
            m_Logger = logger;
            m_Configuration = configuration;
            m_StringLocalizer = stringLocalizer;
            m_UnturnedUserDirectory = unturnedUserDirectory;

            eventBus.Subscribe<UnturnedUserDisconnectedEvent>(plugin, (sp, sender, @event) => OnPlayerDisconnected(sender, @event));
        }

        private Task OnPlayerDisconnected(object? sender, UnturnedUserDisconnectedEvent @event)
        {
            m_LastSenders.TryRemove(@event.User.SteamId.ToString(), out _);
            return Task.CompletedTask;
        }

        public string? GetLastSenderId(UnturnedUser user)
        {
            m_LastSenders.TryGetValue(user.SteamId.ToString(), out var lastSenderId);
            return lastSenderId;
        }

        public async UniTask<bool> SendPrivateMessage(UnturnedUser sender, string targetPlayerName, string message)
        {
            var config = m_Configuration.Get<UEssentialsConfiguration>();
            if (config == null) return false;
            
            var privateMessageSettings = config.PrivateMessage;

            UnturnedUser? targetUser = m_UnturnedUserDirectory.FindUser(targetPlayerName, UserSearchMode.FindByName);

            if (targetUser == null)
            {
                await sender.PrintHintAsync(m_StringLocalizer["PrivateMessage:PlayerNotFound", targetPlayerName]);
                return false;
            }

            // Record last sender
            m_LastSenders[targetUser.SteamId.ToString()] = sender.SteamId.ToString();

            // Send message to target
            await targetUser.PrintHintAsync(m_StringLocalizer["PrivateMessage:FormatTo", sender.DisplayName, message]);

            // Send message to sender
            await sender.PrintHintAsync(m_StringLocalizer["PrivateMessage:FormatFrom", targetUser.DisplayName, message]);

            // Spy functionality
            if (privateMessageSettings.EnableSpy)
            {
                var spyMessage = m_StringLocalizer["PrivateMessage:FormatSpy", sender.DisplayName, targetUser.DisplayName, message];
                foreach (var onlineUser in m_UnturnedUserDirectory.GetOnlineUsers())
                {
                    bool isSpy;
                    lock (m_SpyLock)
                    {
                        isSpy = m_Spies.Contains(onlineUser.Id);
                    }

                    if (isSpy || await onlineUser.HasPermissionAsync("uessentials.privatemessage.spy"))
                    {
                        await onlineUser.PrintHintAsync(spyMessage);
                    }
                }
            }

            return true;
        }

        public bool ToggleSpyMode(string steamId)
        {
            lock (m_SpyLock)
            {
                if (m_Spies.Contains(steamId))
                {
                    m_Spies.Remove(steamId);
                    return false;
                }
                m_Spies.Add(steamId);
                return true;
            }
        }

        public bool IsSpy(string steamId)
        {
            lock (m_SpyLock)
            {
                return m_Spies.Contains(steamId);
            }
        }

        public async UniTask<bool> ReplyPrivateMessage(UnturnedUser sender, string message)
        {
            if (!m_LastSenders.TryGetValue(sender.SteamId.ToString(), out var targetSteamId))
            {
                await sender.PrintHintAsync(m_StringLocalizer["PrivateMessage:NoOneToReply"]);
                return false;
            }

            var targetUser = m_UnturnedUserDirectory.GetOnlineUsers().FirstOrDefault(u => u.SteamId.ToString() == targetSteamId);
            if (targetUser == null)
            {
                await sender.PrintHintAsync(m_StringLocalizer["PrivateMessage:PlayerOffline"]);
                return false;
            }

            // Record last sender (swap)
            m_LastSenders[targetUser.SteamId.ToString()] = sender.SteamId.ToString();

            // Send message to target
            await targetUser.PrintHintAsync(m_StringLocalizer["PrivateMessage:FormatTo", sender.DisplayName, message]);

            // Send message to sender
            await sender.PrintHintAsync(m_StringLocalizer["PrivateMessage:FormatFrom", targetUser.DisplayName, message]);

            return true;
        }
    }
}


