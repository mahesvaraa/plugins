#nullable enable
using OpenMod.API.Ioc;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using KitData = UEssentialsOpenMod.Modules.Kit.Models.Kit;
using OpenMod.Unturned.Users;

namespace UEssentialsOpenMod.Modules.Kit.Services
{
    [Service]
    public interface IKitManager
    {
        IReadOnlyCollection<KitData> Kits { get; }
        Task LoadAsync();
        Task SaveAsync();
        bool Contains(string kitName);
        KitData? GetByName(string kitName);
        void Add(KitData kit);
        bool Delete(string kitName);
        DateTime GetCooldown(ulong steamId, string kitName);
        void SetCooldown(ulong steamId, string kitName, DateTime expiry);
    }
}
