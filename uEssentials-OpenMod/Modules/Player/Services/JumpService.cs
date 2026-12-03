using System.Collections.Generic;
using Microsoft.Extensions.DependencyInjection;
using OpenMod.API.Ioc;
using Steamworks;

namespace UEssentialsOpenMod.Modules.Player.Services
{
    [ServiceImplementation(Lifetime = ServiceLifetime.Singleton)]
    public class JumpService : IJumpService
    {
        private readonly Dictionary<CSteamID, int> m_PlayerMaxJumps = new();

        public void SetMaxJumps(CSteamID steamId, int count)
        {
            if (count <= 1)
            {
                m_PlayerMaxJumps.Remove(steamId);
            }
            else
            {
                m_PlayerMaxJumps[steamId] = count;
            }
        }

        public int GetMaxJumps(CSteamID steamId)
        {
            return m_PlayerMaxJumps.TryGetValue(steamId, out int count) ? count : 1;
        }

        public bool IsJumpModeEnabled(CSteamID steamId)
        {
            return m_PlayerMaxJumps.ContainsKey(steamId);
        }

        public void RemovePlayer(CSteamID steamId)
        {
            m_PlayerMaxJumps.Remove(steamId);
        }
    }
}
