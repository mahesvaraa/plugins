#nullable enable
using OpenMod.API.Ioc;
using System.Threading.Tasks;
using UnityEngine;

namespace UEssentialsOpenMod
{
    [Service]
    public interface IHomeStorage
    {
        Task LoadAsync();
        Task SaveAsync();
        Vector3? GetHome(ulong steamId);
        void SetHome(ulong steamId, Vector3 position);
        bool DeleteHome(ulong steamId);
    }
}
