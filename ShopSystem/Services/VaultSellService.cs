using System.Collections.Generic;
using Microsoft.Extensions.DependencyInjection;
using OpenMod.API.Ioc;
using SDG.Unturned;

namespace ShopSystem.Services
{
    [ServiceImplementation(Lifetime = ServiceLifetime.Singleton)]
    public class VaultSellService : IVaultSellService
    {
        private readonly Dictionary<string, Items> m_OpenVaults = new();

        public void SetVaultOpen(string steamId, Items? items)
        {
            if (items == null)
            {
                m_OpenVaults.Remove(steamId);
            }
            else
            {
                m_OpenVaults[steamId] = items;
            }
        }

        public bool IsVaultOpen(string steamId)
        {
            return m_OpenVaults.ContainsKey(steamId);
        }

        public Items? GetOpenVault(string steamId)
        {
            return m_OpenVaults.TryGetValue(steamId, out var items) ? items : null;
        }
    }
}
