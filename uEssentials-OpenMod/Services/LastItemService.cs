#nullable enable
using System.Collections.Generic;
using Microsoft.Extensions.DependencyInjection;
using OpenMod.API.Ioc;
using SDG.Unturned;

namespace UEssentialsOpenMod.Services
{
    [Service]
    public interface ILastItemService
    {
        void SetLastItem(string steamId, ushort itemId, ushort amount);
        (ushort ItemId, ushort Amount)? GetLastItem(string steamId);
    }

    [PluginServiceImplementation(Lifetime = ServiceLifetime.Singleton)]
    public class LastItemService : ILastItemService
    {
        private readonly Dictionary<string, (ushort, ushort)> m_LastItems = new Dictionary<string, (ushort, ushort)>();
        private readonly object m_Lock = new object();

        public void SetLastItem(string steamId, ushort itemId, ushort amount)
        {
            lock (m_Lock)
            {
                m_LastItems[steamId] = (itemId, amount);
            }
        }

        public (ushort ItemId, ushort Amount)? GetLastItem(string steamId)
        {
            lock (m_Lock)
            {
                if (m_LastItems.TryGetValue(steamId, out var lastItem))
                {
                    return lastItem;
                }
                return null;
            }
        }
    }
}
