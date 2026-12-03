#nullable enable
using OpenMod.API.Ioc;

namespace UEssentialsOpenMod.Services
{
    [Service]
    public interface IGodVanishService
    {
        bool IsGodModeEnabled(string steamId);
        void SetGodMode(string steamId, bool enabled);
        bool ToggleGodMode(string steamId);

        bool IsInfiniteStaminaEnabled(string steamId);
        void SetInfiniteStamina(string steamId, bool enabled);
        bool ToggleInfiniteStamina(string steamId);

        bool IsKeepInventoryEnabled(string steamId);
        void SetKeepInventory(string steamId, bool enabled);
        bool ToggleKeepInventory(string steamId);

        bool IsSpawnProtected(string steamId);
        void SetSpawnProtection(string steamId, int durationSeconds);

        bool IsVanishModeEnabled(string steamId);
        void SetVanishMode(string steamId, bool enabled);
        bool ToggleVanishMode(string steamId);

        bool IsMaxSkillsPersistent(string steamId);
        void SetMaxSkillsPersistent(string steamId, bool enabled);
        bool ToggleMaxSkillsPersistent(string steamId);

        bool IsMaxSkillsOverpowered(string steamId);
        void SetMaxSkillsOverpowered(string steamId, bool enabled);
        bool ToggleMaxSkillsOverpowered(string steamId);
    }
}
