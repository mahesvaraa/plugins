using System.Threading.Tasks;
using OpenMod.API.Eventing;
using OpenMod.Unturned.Players.Chat.Events;
using UEssentialsOpenMod.Services;

namespace UEssentialsOpenMod.Events
{
    public class AuditListener : IEventListener<UnturnedPlayerChattingEvent>
    {
        private readonly IAuditService m_AuditService;

        public AuditListener(IAuditService auditService)
        {
            m_AuditService = auditService;
        }

        public Task HandleEventAsync(object? sender, UnturnedPlayerChattingEvent @event)
        {
            if (@event.Message.StartsWith("/"))
            {
                m_AuditService.AddEntry(
                    @event.Player.SteamId.ToString(),
                    @event.Player.SteamPlayer.playerID.characterName,
                    $"Command: {@event.Message}");
            }
            return Task.CompletedTask;
        }
    }
}
