using System.Collections.Generic;
using System.Threading.Tasks;
using OpenMod.API.Ioc;

namespace RandomVaults
{
    [Service]
    public interface IVaultStorage
    {
        Task LoadAsync(string workingDirectory);
        Task SaveAsync();
        List<VaultInfo> GetVaults();
        void AddVault(VaultInfo vault);
        void RemoveVault(uint instanceID);
        void ClearVaults();
    }
}
