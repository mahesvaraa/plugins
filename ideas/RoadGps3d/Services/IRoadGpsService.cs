#nullable enable
using RoadGps3D.Models;
using SDG.Unturned;
using UnityEngine;

namespace RoadGps3D.Services
{
    public interface IRoadGpsService
    {
        bool StartGps(Player player, Vector3 destination, string destinationName, out string message);
        bool StopGps(ulong steamId);
        ActiveGpsSession? GetSession(ulong steamId);
        bool HasActiveSession(ulong steamId);
        void ClearAll();
    }
}
