#nullable enable
using OpenMod.API.Ioc;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace UEssentialsOpenMod.Services
{
    [Service]
    public interface IWebResourceManager
    {
        IReadOnlyDictionary<string, string> LoadedResources { get; }
        Task LoadWebResourcesAsync();
    }
}
