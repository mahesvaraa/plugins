using SDG.Unturned;
using UnturnedMasterControl.Models;

namespace UnturnedMasterControl.Services
{
    public interface IEnvironmentService
    {
        void ApplySettings();
    }

    public class EnvironmentService : IEnvironmentService
    {
        private readonly IConfigService _configService;

        public EnvironmentService(IConfigService configService)
        {
            _configService = configService;
        }

        public void ApplySettings()
        {
            var settings = _configService.GetConfig<EnvironmentSettings>("Environment");
            if (settings == null) return;

            // Day/Night cycle
            LightingManager.cycle = (uint)settings.DayNightCycle;
            
            // Weather
            if (settings.WeatherIntensity > 0.5f)
            {
                // Logic to start rain or snow based on map
            }
        }
    }
}
