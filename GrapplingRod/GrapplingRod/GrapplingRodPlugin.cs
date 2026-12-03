using System;
using OpenMod.API.Plugins;
using OpenMod.Unturned.Plugins;
using HarmonyLib;
using Microsoft.Extensions.Logging;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using SDG.Unturned;
using System.Reflection;

[assembly: PluginMetadata("GrapplingRod", DisplayName = "GrapplingRod", Author = "Danil", Website = "https://github.com/danil/GrapplingRod")]

namespace GrapplingRod
{
    public class GrapplingRodPlugin : OpenModUnturnedPlugin
    {
        public static GrapplingRodPlugin Instance { get; private set; }
        public GrapplingRodConfiguration ConfigurationInstance { get; private set; }
        private Harmony m_Harmony;

        public static void Log(string message, bool isWarning = false)
        {
            if (Instance == null) return;
            if (isWarning)
                Instance.Logger.LogWarning(message);
            else
                Instance.Logger.LogInformation(message);
        }

        public GrapplingRodPlugin(IServiceProvider serviceProvider) : base(serviceProvider)
        {
            Instance = this;
        }

        protected override async UniTask OnLoadAsync()
        {
            UnturnedLog.info("!!! GRAPPLING ROD PLUGIN LOADING !!!");
            Logger.LogInformation("GrapplingRod plugin is loading...");
            
            // Load configuration
            ConfigurationInstance = Configuration.Get<GrapplingRodConfiguration>();
            if (ConfigurationInstance == null)
            {
                UnturnedLog.info("GrapplingRod: Config null, using defaults.");
                ConfigurationInstance = new GrapplingRodConfiguration();
            }
            
            m_Harmony = new Harmony("com.danil.grapplingrod");
            try 
            {
                Logger.LogInformation("Applying Harmony patches...");
                m_Harmony.PatchAll(typeof(GrapplingRodPlugin).Assembly);
                
                // Проверим, запатчились ли методы
                var patchedMethods = m_Harmony.GetPatchedMethods();
                foreach (var method in patchedMethods)
                {
                    Logger.LogInformation($"Patched method: {method.DeclaringType.Name}.{method.Name}");
                }
                
                UnturnedLog.info("!!! GRAPPLING ROD ALL HARMONY PATCHES APPLIED !!!");
            }
            catch (Exception ex)
            {
                UnturnedLog.error("!!! GRAPPLING ROD HARMONY ERROR: " + ex.ToString());
            }
            
            Logger.LogInformation("GrapplingRod plugin loaded and Harmony patches applied.");
        }

        protected override async UniTask OnUnloadAsync()
        {
            m_Harmony?.UnpatchAll("com.danil.grapplingrod");
            Logger.LogInformation("GrapplingRod plugin unloaded.");
        }
    }
}
