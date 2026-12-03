using System.Threading.Tasks;
using OpenMod.API.Eventing;
using OpenMod.Unturned.Zombies.Events;
using JumpingZombies.Components;
using Microsoft.Extensions.Logging;

namespace JumpingZombies.Events
{
    public class ZombieSpawnListener : IEventListener<UnturnedZombieSpawnedEvent>
    {
        private readonly ILogger<ZombieSpawnListener> _logger;

        public ZombieSpawnListener(ILogger<ZombieSpawnListener> logger)
        {
            _logger = logger;
        }

        public Task HandleEventAsync(object sender, UnturnedZombieSpawnedEvent @event)
        {
            var zombie = @event.Zombie.Zombie;
            if (zombie == null)
            {
                return Task.CompletedTask;
            }

            // Ensure we don't add duplicate components
            if (zombie.gameObject.GetComponent<ZombieJumpComponent>() == null)
            {
                zombie.gameObject.AddComponent<ZombieJumpComponent>();
            }

            return Task.CompletedTask;
        }
    }
}
