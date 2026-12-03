using SDG.Unturned;
using Cysharp.Threading.Tasks;
using Steamworks;

namespace UnturnedMasterControl.Services
{
    public interface IUIManager
    {
        void OpenMainUI(Player player);
        void OpenCategoryUI(Player player, string category);
        void CloseUI(Player player);
        void HandleButtonClick(Player player, string buttonName);
    }

    public class UIManager : IUIManager
    {
        private const ushort MAIN_UI_ID = 23000;
        private const ushort ZOMBIE_UI_ID = 23001;
        private const ushort PLAYER_UI_ID = 23002;
        private const ushort ITEM_UI_ID = 23003;
        private const ushort VEHICLE_UI_ID = 23004;

        private readonly IConfigService _configService;
        private readonly ISecurityService _securityService;
        private readonly ILoggingService _loggingService;
        private readonly IValidationService _validationService;
        private readonly IZombieService _zombieService;
        private readonly IPlayerService _playerService;

        public UIManager(
            IConfigService configService, 
            ISecurityService securityService,
            ILoggingService loggingService,
            IValidationService validationService,
            IZombieService zombieService,
            IPlayerService playerService)
        {
            _configService = configService;
            _securityService = securityService;
            _loggingService = loggingService;
            _validationService = validationService;
            _zombieService = zombieService;
            _playerService = playerService;
            EffectManager.onEffectButtonClicked += OnEffectButtonClicked;
        }

        private void OnEffectButtonClicked(Player player, string buttonName)
        {
            if (buttonName.StartsWith("mc_"))
            {
                HandleButtonClick(player, buttonName);
            }
        }

        public void OpenMainUI(Player player)
        {
            player.setPluginWidgetFlag(EPluginWidgetFlags.Modal, true);
            EffectManager.sendUIEffect(MAIN_UI_ID, (short)MAIN_UI_ID, player.channel.owner.transportConnection, true);
        }

        public void OpenCategoryUI(Player player, string category)
        {
            ushort effectId = category.ToLower() switch
            {
                "zombie" => ZOMBIE_UI_ID,
                "player" => PLAYER_UI_ID,
                "item" => ITEM_UI_ID,
                "vehicle" => VEHICLE_UI_ID,
                _ => MAIN_UI_ID
            };

            EffectManager.askEffectClearByID(MAIN_UI_ID, player.channel.owner.transportConnection);
            EffectManager.sendUIEffect(effectId, (short)effectId, player.channel.owner.transportConnection, true);
            
            UpdateUICategoryValues(player, category);
        }

        private void UpdateUICategoryValues(Player player, string category)
        {
            var steamId = player.channel.owner.playerID.steamID;
            if (category.ToLower() == "zombie")
            {
                var settings = _configService.GetConfig<Models.ZombieSettings>("Zombie");
                EffectManager.sendUIEffectText((short)ZOMBIE_UI_ID, steamId, true, "txt_zombie_health", settings.HealthMultiplier.ToString("F1"));
                EffectManager.sendUIEffectText((short)ZOMBIE_UI_ID, steamId, true, "txt_zombie_damage", settings.DamageMultiplier.ToString("F1"));
            }
        }

        public void CloseUI(Player player)
        {
            player.setPluginWidgetFlag(EPluginWidgetFlags.Modal, false);
            EffectManager.askEffectClearByID(MAIN_UI_ID, player.channel.owner.transportConnection);
            EffectManager.askEffectClearByID(ZOMBIE_UI_ID, player.channel.owner.transportConnection);
            EffectManager.askEffectClearByID(PLAYER_UI_ID, player.channel.owner.transportConnection);
            EffectManager.askEffectClearByID(ITEM_UI_ID, player.channel.owner.transportConnection);
            EffectManager.askEffectClearByID(VEHICLE_UI_ID, player.channel.owner.transportConnection);
        }

        public void HandleButtonClick(Player player, string buttonName)
        {
            // Format: mc_[action]_[category]_[parameter]_[value]
            // Example: mc_inc_zombie_health_0.1
            var parts = buttonName.Split('_');
            if (parts.Length < 5) return;

            string action = parts[1];
            string category = parts[2];
            string parameter = parts[3];
            if (!float.TryParse(parts[4], out float value)) return;

            ProcessUIAction(player, action, category, parameter, value).Forget();
        }

        private async UniTaskVoid ProcessUIAction(Player player, string action, string category, string parameter, float value)
        {
            string cat = category.ToLower();
            float delta = (action == "inc" ? value : -value);
            float newVal = 0;
            bool success = false;

            if (cat == "zombie")
            {
                var settings = _configService.GetConfig<Models.ZombieSettings>("Zombie");
                if (parameter == "health") newVal = settings.HealthMultiplier + delta;
                else if (parameter == "damage") newVal = settings.DamageMultiplier + delta;
                
                if (newVal > 0)
                {
                    await _configService.SaveChangeAsync("Zombie", parameter, newVal.ToString("F1"));
                    _zombieService.ApplySettings();
                    success = true;
                }
            }
            else if (cat == "player")
            {
                var settings = _configService.GetConfig<Models.PlayerSettings>("Player");
                if (parameter == "health") newVal = settings.MaxHealth + delta;
                else if (parameter == "xp") newVal = settings.ExperienceMultiplier + delta;
                
                if (newVal > 0)
                {
                    await _configService.SaveChangeAsync("Player", parameter, newVal.ToString("F1"));
                    _playerService.ApplySettings();
                    success = true;
                }
            }
            // Add other categories as needed...

            if (success)
            {
                UpdateUICategoryValues(player, category);
                _loggingService.Log($"UI Action: {player.name} changed {category}.{parameter} to {newVal:F1}");
            }
        }
    }
}
