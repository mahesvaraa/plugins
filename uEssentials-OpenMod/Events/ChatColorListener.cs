using System.Threading.Tasks;
using OpenMod.API.Eventing;
using OpenMod.Core.Eventing;
using OpenMod.Unturned.Players.Chat.Events;
using UEssentialsOpenMod.Services;
using UnityEngine;

namespace UEssentialsOpenMod.Events
{
    public class ChatColorListener : IEventListener<UnturnedPlayerChattingEvent>
    {
        private readonly IChatColorService m_ChatColorService;

        public ChatColorListener(IChatColorService chatColorService)
        {
            m_ChatColorService = chatColorService;
        }

        [EventListener(Priority = EventListenerPriority.Normal)]
        public Task HandleEventAsync(object? sender, UnturnedPlayerChattingEvent @event)
        {
            Color? customColor = m_ChatColorService.GetColor(@event.Player.SteamId.m_SteamID);
            if (customColor.HasValue)
            {
                @event.Color = customColor.Value;
            }
            return Task.CompletedTask;
        }
    }
}
