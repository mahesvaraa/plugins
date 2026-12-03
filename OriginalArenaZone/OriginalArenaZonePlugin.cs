using System;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Logging;
using OpenMod.API.Plugins;
using OpenMod.Unturned.Plugins;
using HarmonyLib;
using OriginalArenaZone.Components;
using UnityEngine;

[assembly: PluginMetadata("OriginalArenaZone", Author = "Danila", DisplayName = "Original Arena Zone")]

namespace OriginalArenaZone
{
    public class OriginalArenaZonePlugin : OpenModUnturnedPlugin
    {
        private readonly ILogger<OriginalArenaZonePlugin> m_Logger;
        private Harmony m_Harmony;

        public OriginalArenaZonePlugin(ILogger<OriginalArenaZonePlugin> logger, IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_Logger = logger;
        }

        public static ZoneController ZoneController { get; private set; }

        protected override async UniTask OnLoadAsync()
        {
            m_Logger.LogInformation("OriginalArenaZone loading...");
            
            m_Harmony = new Harmony("com.danila.originalarenazone");
            m_Harmony.PatchAll(GetType().Assembly);

            m_Logger.LogInformation("Harmony patches applied.");
            
            GameObject go = new GameObject("OriginalArenaZoneController");
            ZoneController = go.AddComponent<ZoneController>();
            UnityEngine.Object.DontDestroyOnLoad(go);
            
            return;
        }

        protected override async UniTask OnUnloadAsync()
        {
            m_Harmony.UnpatchAll("com.danila.originalarenazone");
            if (ZoneController != null)
            {
                UnityEngine.Object.Destroy(ZoneController.gameObject);
            }
            m_Logger.LogInformation("OriginalArenaZone unloaded.");
            
            return;
        }
    }
}
