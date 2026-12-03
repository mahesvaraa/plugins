using System.Threading.Tasks;
using OpenMod.API.Eventing;
using OpenMod.Unturned.Players.Life.Events;
using UEssentialsOpenMod.Services;

namespace UEssentialsOpenMod.Events
{
    public class DeathListener : IEventListener<UnturnedPlayerDeathEvent>
    {
        private readonly IDeathService m_DeathService;

        public DeathListener(IDeathService deathService)
        {
            m_DeathService = deathService;
        }

        public Task HandleEventAsync(object? sender, UnturnedPlayerDeathEvent @event)
        {
            m_DeathService.SetLastDeath(@event.Player.SteamId.ToString(), @event.Player.Player.transform.position);
            return Task.CompletedTask;
        }
    }
}
