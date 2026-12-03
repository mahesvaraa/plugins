using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using OpenMod.API.Plugins;
using OpenMod.Unturned.Plugins;
using SDG.Provider;

[assembly: PluginMetadata("Feli.AdvancedCosmetics", 
    DisplayName = "Advanced Cosmetics",
    Author = "Feli",
    Description = "Allows your users to setup their cosmetics with commands",
    Website = "https://discord.gg/4FF2548"
)]

namespace Feli.OpenMod.AdvancedCosmetics
{
    public class Plugin : OpenModUnturnedPlugin
    {
        public Plugin(IServiceProvider serviceProvider) : base(serviceProvider)
        {
        }

        protected override async UniTask OnLoadAsync()
        {
            await base.OnLoadAsync();

            var econInfoPath = Path.Combine(WorkingDirectory, "econinfo.json");
            if (!File.Exists(econInfoPath))
            {
                GenerateEconInfo(econInfoPath);
            }
        }

        private void GenerateEconInfo(string path)
        {
            try
            {
                var prop = typeof(TempSteamworksEconomy).GetProperty("econInfo", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
                if (prop == null)
                {
                    Logger.LogWarning("Could not find TempSteamworksEconomy.econInfo property.");
                    return;
                }

                var econInfo = prop.GetValue(null) as Dictionary<int, UnturnedEconInfo>;
                if (econInfo == null)
                {
                    Logger.LogWarning("TempSteamworksEconomy.econInfo is null or not a Dictionary<int, UnturnedEconInfo>.");
                    return;
                }

                var json = JsonConvert.SerializeObject(econInfo.Values, Formatting.Indented);
                File.WriteAllText(path, json);
                Logger.LogInformation($"Generated {path}");
            }
            catch (Exception ex)
            {
                Logger.LogError($"Failed to generate econinfo.json: {ex.Message}");
            }
        }
    }
}
