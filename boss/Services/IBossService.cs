using SDG.Unturned;

namespace MegaBoss.Services
{
    public interface IBossService
    {
        bool IsActive { get; }
        Player? BossPlayer { get; }
        float CurrentHealth { get; }
        float MaxHealth { get; }

        bool MakeBoss(Player player);
        void StopBoss();
    }
}
