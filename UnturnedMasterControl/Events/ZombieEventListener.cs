using System;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using OpenMod.API.Eventing;
using OpenMod.Unturned.Zombies.Events;
using UnturnedMasterControl.Services;

namespace UnturnedMasterControl.Events
{
    public class ZombieEventListener : IEventListener<UnturnedZombieRevivedEvent>, IEventListener<UnturnedZombieAddedEvent>
    {
        private readonly IZombieService _zombieService;

        public ZombieEventListener(IZombieService zombieService)
        {
            _zombieService = zombieService;
        }

        public async Task HandleEventAsync(object sender, UnturnedZombieRevivedEvent @event)
        {
            _zombieService.ApplyToZombie(@event.Zombie.Zombie);
            await Task.CompletedTask;
        }

        public async Task HandleEventAsync(object sender, UnturnedZombieAddedEvent @event)
        {
            _zombieService.ApplyToZombie(@event.Zombie.Zombie);
            await Task.CompletedTask;
        }
    }
}
