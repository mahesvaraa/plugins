using System.Collections.Generic;
using System.Threading.Tasks;
using OpenMod.API.Ioc;
using UEssentialsOpenMod.Modules.Kit.Models;

namespace UEssentialsOpenMod.Services
{
    [Service]
    public interface IInventorySaveService
    {
        Task SaveInventoryAsync(string playerId, string slot, List<AbstractKitItem> items);
        Task<List<AbstractKitItem>?> LoadInventoryAsync(string playerId, string slot);
        Task<List<string>> GetSlotsAsync(string playerId);
    }
}
