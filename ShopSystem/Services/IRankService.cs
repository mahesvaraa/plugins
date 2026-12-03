using System.Threading.Tasks;
using OpenMod.API.Ioc;

namespace ShopSystem.Services
{
    [Service]
    public interface IRankService
    {
        string GetRankName(int points);
        int GetPointsToNextRank(int points);
        string? GetNextRankName(int points);
    }
}
