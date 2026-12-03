#nullable enable
using OpenMod.API.Ioc;
using System.Threading.Tasks;
using UnityEngine;

namespace UEssentialsOpenMod.Services
{
    [Service]
    public interface IChatColorService
    {
        Task LoadAsync();
        Task SaveAsync();
        Color? GetColor(ulong steamId);
        void SetColor(ulong steamId, Color color);
        bool RemoveColor(ulong steamId);
    }
}
