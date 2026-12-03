using System.Collections.Generic;
using Microsoft.Extensions.DependencyInjection;
using OpenMod.API.Ioc;
using UnityEngine;

namespace UEssentialsOpenMod.Services
{
    [ServiceImplementation(Lifetime = ServiceLifetime.Singleton)]
    public class DeathService : IDeathService
    {
        private readonly Dictionary<string, Vector3> m_LastDeaths = new();

        public void SetLastDeath(string playerId, Vector3 position)
        {
            m_LastDeaths[playerId] = position;
        }

        public Vector3? GetLastDeath(string playerId)
        {
            if (m_LastDeaths.TryGetValue(playerId, out var pos))
            {
                return pos;
            }
            return null;
        }
    }

    [Service]
    public interface IDeathService
    {
        void SetLastDeath(string playerId, Vector3 position);
        Vector3? GetLastDeath(string playerId);
    }
}
