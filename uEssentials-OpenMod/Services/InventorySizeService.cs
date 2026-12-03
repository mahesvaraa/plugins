using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using OpenMod.API.Ioc;
using OpenMod.API.Permissions;
using OpenMod.API.Plugins;
using OpenMod.Unturned.Players;
using OpenMod.Unturned.Users;
using OpenMod.API.Users;
using OpenMod.Core.Helpers;
using Microsoft.Extensions.Configuration;
using SDG.Unturned;
using Cysharp.Threading.Tasks;
using OpenMod.API.Eventing;
using OpenMod.Unturned.Players.Connections.Events;
using OpenMod.Unturned.Players.Life.Events;

namespace UEssentialsOpenMod.Services
{
    [Service]
    public interface IInventorySizeService
    {
        (byte width, byte height)? GetCustomBackpackSize(string steamId);
        Task UpdateCachedSizeAsync(UnturnedPlayer player);
        void RegisterPermissions();
    }

    [PluginServiceImplementation(Lifetime = ServiceLifetime.Singleton)]
    public class InventorySizeService : IInventorySizeService, 
        IEventListener<UnturnedPlayerConnectedEvent>,
        IEventListener<UnturnedPlayerRevivedEvent>
    {
        private readonly IPluginAccessor<UEssentialsOpenModPlugin> m_PluginAccessor;
        private readonly IPermissionChecker m_PermissionChecker;
        private readonly IPermissionRegistry m_PermissionRegistry;
        private readonly IUnturnedUserDirectory m_UnturnedUserDirectory;
        private readonly Dictionary<string, (byte width, byte height)> m_CachedSizes = new();
        private readonly object m_Lock = new();

        public InventorySizeService(
            IPluginAccessor<UEssentialsOpenModPlugin> pluginAccessor,
            IPermissionChecker permissionChecker,
            IPermissionRegistry permissionRegistry,
            IUnturnedUserDirectory unturnedUserDirectory)
        {
            m_PluginAccessor = pluginAccessor;
            m_PermissionChecker = permissionChecker;
            m_PermissionRegistry = permissionRegistry;
            m_UnturnedUserDirectory = unturnedUserDirectory;
        }

        public async Task HandleEventAsync(object? sender, UnturnedPlayerConnectedEvent @event)
        {
            await UpdateCachedSizeAsync(@event.Player);
        }

        public async Task HandleEventAsync(object? sender, UnturnedPlayerRevivedEvent @event)
        {
            // Re-apply size after death/revive
            await UpdateCachedSizeAsync(@event.Player);
        }

        public (byte width, byte height)? GetCustomBackpackSize(string steamId)
        {
            lock (m_Lock)
            {
                if (m_CachedSizes.TryGetValue(steamId, out var size))
                {
                    return size;
                }
            }
            return null;
        }

        public void RegisterPermissions()
        {
            var plugin = m_PluginAccessor.Instance;
            var config = plugin?.Configuration.Get<UEssentialsConfiguration>();
            if (config == null || !config.InventorySize.Enabled) return;

            foreach (var sizePerm in config.InventorySize.PermissionBasedSizes)
            {
                if (plugin != null && !string.IsNullOrEmpty(sizePerm.Permission))
                {
                    m_PermissionRegistry.RegisterPermission(plugin, sizePerm.Permission, "Inventory size permission");
                }
            }
        }

        public async Task UpdateCachedSizeAsync(UnturnedPlayer player)
        {
            var plugin = m_PluginAccessor.Instance;
            var config = plugin?.Configuration.Get<UEssentialsConfiguration>();
            if (config == null || !config.InventorySize.Enabled) return;

            var steamId = player.SteamId.ToString();
            (byte width, byte height) bestSize = (0, 0);

            var sortedSizes = config.InventorySize.PermissionBasedSizes
                .OrderByDescending(s => s.BackpackWidth * s.BackpackHeight)
                .ToList();

            // Admins get the best size by default
            if (player.Player.channel.owner.isAdmin && sortedSizes.Count > 0)
            {
                var best = sortedSizes[0];
                bestSize = (best.BackpackWidth, best.BackpackHeight);
            }
            else
            {
                // Optimization: use the player directly if possible to avoid FindUser
                var user = m_UnturnedUserDirectory.GetUser(player.Player);
                if (user != null)
                {
                    foreach (var sizePerm in sortedSizes)
                    {
                        try
                        {
                            if (await m_PermissionChecker.CheckPermissionAsync(user, sizePerm.Permission) == PermissionGrantResult.Grant)
                            {
                                bestSize = (sizePerm.BackpackWidth, sizePerm.BackpackHeight);
                                break;
                            }
                        }
                        catch (System.Exception)
                        {
                            // Ignore unregistered permission errors
                        }
                    }
                }
            }

            lock (m_Lock)
            {
                if (bestSize.width > 0 && bestSize.height > 0)
                {
                    m_CachedSizes[steamId] = bestSize;
                }
                else
                {
                    m_CachedSizes.Remove(steamId);
                }
            }

            // Apply to Hands (p=2) only
            if (bestSize.width > 0 && bestSize.height > 0)
            {
                await UniTask.SwitchToMainThread();
                
                // Hands (index 2)
                var hands = player.Player.inventory.items[2];
                if (hands != null && (hands.width < bestSize.width || hands.height < bestSize.height))
                {
                    hands.resize(bestSize.width, bestSize.height);
                }
            }
        }
    }
}
