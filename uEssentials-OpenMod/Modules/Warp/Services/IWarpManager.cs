#nullable enable
using OpenMod.API.Ioc;
using System.Collections.Generic;
using System.Threading.Tasks;
using UEssentialsOpenMod.Modules.Warp.Models;

namespace UEssentialsOpenMod.Modules.Warp.Services
{
    [Service]
    public interface IWarpManager
    {
        IReadOnlyCollection<WarpData> Warps { get; }
        int Count { get; }
        Task LoadWarpsAsync();
        Task SaveWarpsAsync();
        bool Contains(string warpName);
        void Add(WarpData warp);
        WarpData? GetByName(string warpName);
        bool Delete(string warpName);
    }
}
