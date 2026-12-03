using UEssentialsOpenMod.Extensions;
using System;
using System.Threading.Tasks;
using Microsoft.Extensions.Localization;
using OpenMod.API.Eventing;
using OpenMod.Core.Eventing;
using OpenMod.Unturned.Players.Chat.Events;
using UEssentialsOpenMod.Services;

namespace UEssentialsOpenMod.Events
{
    public class MuteListener : IEventListener<UnturnedPlayerChattingEvent>
    {
        private readonly IMuteService m_MuteService;
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;

        public MuteListener(IMuteService muteService, IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer)
        {
            m_MuteService = muteService;
            m_StringLocalizer = stringLocalizer;
        }

        [EventListener(Priority = EventListenerPriority.High)]
        public async Task HandleEventAsync(object? sender, UnturnedPlayerChattingEvent @event)
        {
            var mute = await m_MuteService.GetMuteAsync(@event.Player.SteamId.ToString());
            if (mute != null)
            {
                @event.IsCancelled = true;
                string durationStr = mute.IsPermanent ? "Permanent" : (mute.EndTime.Value - DateTime.Now).ToString(@"dd\.hh\:mm\:ss");
                await @event.Player.PrintHintAsync(m_StringLocalizer["MUTED_MESSAGE", durationStr, mute.Reason]);
            }
        }
    }
}
