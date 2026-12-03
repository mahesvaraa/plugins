#nullable enable
using System.Collections.Concurrent;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using OpenMod.API.Ioc;
using UEssentialsOpenMod.Modules.Kit.Models;
using KitModel = UEssentialsOpenMod.Modules.Kit.Models.Kit;

namespace UEssentialsOpenMod.Modules.Kit.Models
{
    [Service]
    public interface ICooldownData
    {
        ConcurrentDictionary<ulong, PlayerCooldown> PlayerCooldowns { get; }
        UniTask LoadAsync();
        UniTask SaveAsync();
        void ClearExpiredCooldowns(ulong playerId, KitModel kit);
    }
}
