using OpenMod.API.Ioc;

namespace GuardedAirdrop.Services
{
    [Service]
    public interface IGuardedAirdropService
    {
        bool IsEventActive { get; }
        bool StartGuardedAirdropEvent();
        void StopActiveEvent();
    }
}
