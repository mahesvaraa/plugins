using System;
using OpenMod.API.Ioc;
using SDG.Unturned;
using UnturnedMasterControl.Models;
using UnturnedMasterControl.Services;

namespace UnturnedMasterControl.Services
{
    [Service]
    public interface IPlayerService
    {
        void ApplySettings();
        void ApplyToPlayer(Player player);
    }

    public class PlayerService : IPlayerService
    {
        private readonly IConfigService _configService;

        public PlayerService(IConfigService configService)
        {
            _configService = configService;
        }

        public void ApplySettings()
        {
            var settings = _configService.GetConfig<PlayerSettings>("Player");
            
            // Global config changes if applicable
            var config = Provider.modeConfigData.Players;
            config.Experience_Multiplier = settings.ExperienceMultiplier;
            // config.Fall_Damage_Multiplier = settings.FallDamageMultiplier; // Might not exist directly in modeConfigData
        }

        public void ApplyToPlayer(Player player)
        {
            var settings = _configService.GetConfig<PlayerSettings>("Player");

            // Apply multipliers to movement
            // Note: In Unturned, speed and jump are often handled in PlayerMovement
            // but many values are calculated every frame. We might need patches.
            
            // For simple things like XP/Reputation, we can hook into events.
        }
    }
}
