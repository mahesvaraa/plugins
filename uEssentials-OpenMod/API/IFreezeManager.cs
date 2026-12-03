#nullable enable
using Cysharp.Threading.Tasks;
using OpenMod.API.Ioc;
using OpenMod.Unturned.Players;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace UEssentialsOpenMod.API
{
    [Service]
    public interface IFreezeManager
    {
        UniTask FreezePlayerAsync(UnturnedPlayer player);
        UniTask UnfreezePlayerAsync(UnturnedPlayer player);
        bool IsFrozen(UnturnedPlayer player);
        IReadOnlyCollection<ulong> GetFrozenPlayers();
    }
}