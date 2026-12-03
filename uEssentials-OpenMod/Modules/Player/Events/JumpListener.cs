using System.Threading.Tasks;
using OpenMod.API.Eventing;
using OpenMod.Unturned.Users.Events;
using UEssentialsOpenMod.Modules.Player.Components;
using UEssentialsOpenMod.Modules.Player.Services;

namespace UEssentialsOpenMod.Modules.Player.Events
{
    public class JumpListener : IEventListener<UnturnedUserConnectedEvent>
    {
        private readonly IJumpService m_JumpService;

        public JumpListener(IJumpService jumpService)
        {
            m_JumpService = jumpService;
        }

        public Task HandleEventAsync(object? sender, UnturnedUserConnectedEvent @event)
        {
            var player = @event.User.Player.Player;
            var jumpComp = player.gameObject.GetComponent<JumpComponent>();
            if (jumpComp == null)
            {
                jumpComp = player.gameObject.AddComponent<JumpComponent>();
            }

            jumpComp.MaxJumps = m_JumpService.GetMaxJumps(player.channel.owner.playerID.steamID);
            jumpComp.ResetJumps();

            return Task.CompletedTask;
        }
    }
}
