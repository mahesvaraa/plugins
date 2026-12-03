using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Extensions.DependencyInjection;
using OpenMod.API.Ioc;
using UnityEngine;
using ZonePlugin.Models;

namespace ZonePlugin.Services
{
    [ServiceImplementation(Lifetime = ServiceLifetime.Singleton)]
    public class ZoneManager : IZoneManager
    {
        private readonly List<ZoneData> m_Zones;

        public ZoneManager()
        {
            m_Zones = new List<ZoneData>();
        }

        public void AddZone(ZoneData zone)
        {
            m_Zones.Add(zone);
        }

        public IReadOnlyList<ZoneData> GetZones()
        {
            return m_Zones.AsReadOnly();
        }

        public void ClearZones()
        {
            m_Zones.Clear();
        }

        public bool IsInAnyZone(Vector3 position, out ZoneData zone)
        {
            zone = m_Zones.FirstOrDefault(z => z.IsInside(position));
            return zone != null;
        }
    }
}
