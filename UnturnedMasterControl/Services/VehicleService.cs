using SDG.Unturned;
using UnturnedMasterControl.Models;

namespace UnturnedMasterControl.Services
{
    public interface IVehicleService
    {
        void ApplySettings();
    }

    public class VehicleService : IVehicleService
    {
        private readonly IConfigService _configService;

        public VehicleService(IConfigService configService)
        {
            _configService = configService;
        }

        public void ApplySettings()
        {
            var settings = _configService.GetConfig<VehicleSettings>("Vehicle");
            if (settings == null) return;

            // Vehicle settings are often per-instance, but some can be global
            // We'll apply global multipliers if available in SDG.Unturned
        }
    }
}
