using SDG.Unturned;
using UnityEngine;
using OpenMod.API.Ioc;

namespace AirStrike.API
{
    [Service]
    public interface IAirstrikeService
    {
        void CallAirstrike(Vector3 targetPosition, SteamPlayer caller);
    }
}
