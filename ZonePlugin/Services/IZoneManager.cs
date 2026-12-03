using System.Collections.Generic;
using OpenMod.API.Ioc;
using ZonePlugin.Models;
using UnityEngine;

namespace ZonePlugin.Services
{
    [Service]
    public interface IZoneManager
    {
        void AddZone(ZoneData zone);
        IReadOnlyList<ZoneData> GetZones();
        void ClearZones();
        bool IsInAnyZone(Vector3 position, out ZoneData zone);
    }
}
