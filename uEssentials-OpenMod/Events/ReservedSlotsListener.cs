using System.Threading.Tasks;
using OpenMod.API.Eventing;
using OpenMod.Core.Eventing;
using OpenMod.Unturned.Users.Events;
using OpenMod.API.Permissions;
using OpenMod.API.Plugins;
using SDG.Unturned;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Configuration;

namespace UEssentialsOpenMod.Events
{
    public class ReservedSlotsListener : IEventListener<UnturnedUserConnectingEvent>
    {
        private readonly IPluginAccessor<UEssentialsOpenModPlugin> m_PluginAccessor;
        private readonly IPermissionRegistry m_PermissionRegistry;
        private readonly IPermissionChecker m_PermissionChecker;
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;

        public ReservedSlotsListener(
            IPluginAccessor<UEssentialsOpenModPlugin> pluginAccessor,
            IPermissionRegistry permissionRegistry,
            IPermissionChecker permissionChecker,
            IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer)
        {
            m_PluginAccessor = pluginAccessor;
            m_PermissionRegistry = permissionRegistry;
            m_PermissionChecker = permissionChecker;
            m_StringLocalizer = stringLocalizer;
        }

        [EventListener(Priority = EventListenerPriority.High)]
        public async Task HandleEventAsync(object? sender, UnturnedUserConnectingEvent @event)
        {
            var config = m_PluginAccessor.Instance!.Configuration.Get<UEssentialsConfiguration>();
            var settings = config.ReservedSlots;

            if (!settings.Enabled)
            {
                return;
            }

            int currentPlayers = Provider.clients.Count;
            int maxPlayers = Provider.maxPlayers;
            int reservedCount = settings.Count;

            // If the server is full (within the reserved slot range)
            if (currentPlayers >= (maxPlayers - reservedCount))
            {
                // Check if the player has permission to use reserved slots
                // Note: @event.User might be partial or fully constructed depending on stage, but should support permissions
                var result = await m_PermissionChecker.CheckPermissionAsync(@event.User, settings.Permission);
                
                if (result != PermissionGrantResult.Grant)
                {
                    await @event.RejectAsync(m_StringLocalizer["RESERVED_SLOTS_FULL"]);
                }
            }
        }
    }
}
