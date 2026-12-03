using System;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using OpenMod.API.Eventing;
using OpenMod.Unturned.Players.Input.Events;
using OpenMod.Unturned.Users;
using PurchaseZones.Services;

namespace PurchaseZones.Events
{
    public class PlayerInputHandler : IEventListener<UnturnedPlayerPluginKeyStateChangedEvent>
    {
        private readonly PurchaseZoneManager m_ZoneManager;
        private readonly IUnturnedUserDirectory m_UserDirectory;

        public PlayerInputHandler(
            PurchaseZoneManager zoneManager,
            IUnturnedUserDirectory userDirectory)
        {
            m_ZoneManager = zoneManager;
            m_UserDirectory = userDirectory;
        }

        public async Task HandleEventAsync(object? sender, UnturnedPlayerPluginKeyStateChangedEvent @event)
        {
            // Only process when key is pressed down (not released)
            if (!@event.State) return;

            // Plugin Key 1 is default 'J'
            if (@event.Key != 0) return;

            var user = m_UserDirectory.GetUser(@event.Player.Id);
            if (user == null) return;

            try 
            {
                await m_ZoneManager.PurchaseAsync(user);
            }
            catch (Exception)
            {
                // Exceptions like UserFriendlyException are handled by OpenMod for commands,
                // but for events we should be careful or just let it be if it's already sent a message.
                // In PurchaseAsync, PrintMessageAsync is called on success. 
                // Exceptions might not send a message if they are caught here.
            }
        }
    }
}
