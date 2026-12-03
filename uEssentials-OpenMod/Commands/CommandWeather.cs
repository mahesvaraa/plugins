using UEssentialsOpenMod.Extensions;
using System;
using System.Linq;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Localization;
using OpenMod.API.Commands;
using OpenMod.Core.Commands;
using OpenMod.Core.Permissions;
using OpenMod.Unturned.Commands;
using SDG.Unturned;

namespace UEssentialsOpenMod.Commands
{
    [Command("weather")]
    [CommandDescription("Changes the weather.")]
    [CommandSyntax("<storm/rain/snow/clear/none>")]
    [RegisterCommandPermission("uessentials.weather")]
    public class CommandWeather : UnturnedCommand
    {
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;

        public CommandWeather(
            IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_StringLocalizer = stringLocalizer;
        }

        protected override async UniTask OnExecuteAsync()
        {
            if (Context.Parameters.Count != 1)
            {
                throw new CommandWrongUsageException(Context);
            }

            string weather = Context.Parameters[0].ToLower();

            await UniTask.SwitchToMainThread();

            switch (weather)
            {
                case "storm":
                case "rain":
                    var rainAssets = new System.Collections.Generic.List<WeatherAssetBase>();
                    Assets.find(rainAssets);
                    foreach (var asset in rainAssets)
                    {
                        if (asset.name.ToLower().Contains("rain") || asset.name.ToLower().Contains("storm"))
                        {
                            LightingManager.ActivatePerpetualWeather(asset);
                            await Context.Actor.PrintHintAsync(m_StringLocalizer["WEATHER_CHANGED", asset.name]);
                            return;
                        }
                    }
                    break;
                case "snow":
                    var snowAssets = new System.Collections.Generic.List<WeatherAssetBase>();
                    Assets.find(snowAssets);
                    foreach (var asset in snowAssets)
                    {
                        if (asset.name.ToLower().Contains("snow"))
                        {
                            LightingManager.ActivatePerpetualWeather(asset);
                            await Context.Actor.PrintHintAsync(m_StringLocalizer["WEATHER_CHANGED", asset.name]);
                            return;
                        }
                    }
                    break;
                case "clear":
                case "none":
                    LightingManager.ResetScheduledWeather();
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["WEATHER_CLEARED"]);
                    return;
                default:
                    // Try to find weather by name/guid
                    var allAssets = new System.Collections.Generic.List<WeatherAssetBase>();
                    Assets.find(allAssets);
                    var customWeather = allAssets.FirstOrDefault(a => a.name.Equals(weather, StringComparison.OrdinalIgnoreCase));
                    if (customWeather != null)
                    {
                        LightingManager.ActivatePerpetualWeather(customWeather);
                        await Context.Actor.PrintHintAsync(m_StringLocalizer["WEATHER_CHANGED", customWeather.name]);
                        return;
                    }
                    break;
            }

            var availableAssets = new System.Collections.Generic.List<WeatherAssetBase>();
            Assets.find(availableAssets);
            var availableWeathers = availableAssets
                .Select(a => a.name)
                .Distinct()
                .ToList();

            if (availableWeathers.Count > 0)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["WEATHER_NOT_FOUND_LIST", weather, string.Join(", ", availableWeathers)]);
            }
            else
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["WEATHER_NOT_FOUND", weather]);
            }
        }
    }
}
