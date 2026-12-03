using System;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using OpenMod.API.Ioc;
using SDG.Unturned;
using Steamworks;

namespace DynamicNPC
{
    [Service]
    public interface INPCManager
    {
        UniTask SpawnNPCsAsync(DynamicNPCConfiguration config);
        Player GetNpcBySteamId(CSteamID steamId);
        NPCConfig GetConfigBySteamId(CSteamID steamId);
        ValueTask DisposeAsync();
    }
}
