using System.Collections.Generic;
using OpenMod.API.Ioc;
using Steamworks;

namespace UEssentialsOpenMod.Modules.Player.Services
{
    [Service]
    public interface IJumpService
    {
        void SetMaxJumps(CSteamID steamId, int count);
        int GetMaxJumps(CSteamID steamId);
        bool IsJumpModeEnabled(CSteamID steamId);
        void RemovePlayer(CSteamID steamId);
    }
}
