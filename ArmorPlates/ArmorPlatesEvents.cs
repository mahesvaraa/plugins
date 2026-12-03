using System.Threading.Tasks;
using OpenMod.API.Eventing;
using OpenMod.Unturned.Players.Life.Events;
using SDG.Unturned;
using UnityEngine;

namespace ArmorPlates
{
    public class ArmorPlatesEvents : IEventListener<UnturnedPlayerSpawnedEvent>
    {
        public Task HandleEventAsync(object sender, UnturnedPlayerSpawnedEvent @event)
        {
            var player = @event.Player.Player;
            if (player.GetComponent<ArmorPlatesComponent>() == null)
            {
                var component = player.gameObject.AddComponent<ArmorPlatesComponent>();
                component.Init(player);
                component.SetArmor(0); // Start with 0 armor
            }
            return Task.CompletedTask;
        }
    }
}
