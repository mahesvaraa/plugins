using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Localization;
using OpenMod.API.Plugins;
using OpenMod.Unturned.Plugins;
using SDG.Unturned;
using HarmonyLib;
using Steamworks;
using System.Linq;

[assembly: PluginMetadata("DynamicNPC", DisplayName = "Dynamic NPC")]

namespace DynamicNPC
{
    public class DynamicNPCPlugin : OpenModUnturnedPlugin
    {
        private readonly INPCManager m_NpcManager;
        private readonly ILogger<DynamicNPCPlugin> m_Logger;
        private Harmony? m_Harmony;

        public DynamicNPCPlugin(
            INPCManager npcManager,
            ILogger<DynamicNPCPlugin> logger,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_NpcManager = npcManager;
            m_Logger = logger;
        }

        protected override async UniTask OnLoadAsync()
        {
            m_Logger.LogInformation("========================================");
            m_Logger.LogInformation("DynamicNPC: ПЛАГИН ЗАГРУЖАЕТСЯ...");
            m_Logger.LogInformation("========================================");

            try
            {
                m_Harmony = new Harmony("com.dynamicnpc.patch");
                m_Harmony.PatchAll(GetType().Assembly);
                
                var patchedMethods = m_Harmony.GetPatchedMethods();
                m_Logger.LogInformation($"DynamicNPC: Harmony patches applied successfully! Total patched methods: {patchedMethods.Count()}");
                foreach (var method in patchedMethods)
                {
                    m_Logger.LogInformation($"DynamicNPC: Patched method: {method.DeclaringType?.FullName}.{method.Name}");
                }
            }
            catch (Exception ex)
            {
                m_Logger.LogError(ex, "DynamicNPC: Failed to apply Harmony patches!");
            }

            // Force reload configuration
            var config = new DynamicNPCConfiguration();
            Configuration.Bind(config);
            
            if (config.Npcs == null || config.Npcs.Count == 0)
            {
                m_Logger.LogWarning("DynamicNPC: Список Npcs пуст в основном конфиге. Пробую секцию 'Npcs'...");
                config.Npcs = Configuration.GetSection("Npcs").Get<List<NPCConfig>>() ?? new List<NPCConfig>();
            }

            if (config.Npcs == null || config.Npcs.Count == 0)
            {
                m_Logger.LogError("DynamicNPC: ОШИБКА! В конфиге 0 NPC. Проверьте config.yaml!");
            }
            else
            {
                m_Logger.LogInformation($"DynamicNPC: Успешно найдено {config.Npcs.Count} NPC в конфиге.");
                foreach(var npc in config.Npcs)
                {
                    m_Logger.LogInformation($" - NPC ID: {npc.Id}, Name: {npc.PlayerName}");
                }
            }

            if (Level.isLoaded)
            {
                m_Logger.LogInformation("DynamicNPC: Уровень уже загружен, спавню NPC...");
                await m_NpcManager.SpawnNPCsAsync(config);
                
                // Подписываемся на вход новых игроков, чтобы гарантировать видимость NPC для них
                Provider.onServerConnected += OnPlayerConnected;
            }
            else
            {
                m_Logger.LogInformation("DynamicNPC: Ожидание загрузки уровня для спавна NPC...");
                Level.onLevelLoaded += (level) => OnLevelLoaded(level);
            }

            m_Logger.LogInformation("DynamicNPC: Плагин успешно инициализирован!");
        }

        private void OnPlayerConnected(CSteamID steamID)
        {
            // Мы больше не отправляем пакеты PlayerConnected вручную, 
            // так как Unturned делает это автоматически для всех в Provider.clients.
            // Это исправляет дублирование NPC при входе игрока.
        }

        private void OnLevelLoaded(int level)
        {
            Level.onLevelLoaded -= (l) => OnLevelLoaded(l);
            m_Logger.LogInformation($"DynamicNPC: Уровень {level} загружен. Запуск спавна...");
            
            var config = new DynamicNPCConfiguration();
            Configuration.Bind(config);
            if (config.Npcs == null || config.Npcs.Count == 0)
            {
                config.Npcs = Configuration.GetSection("Npcs").Get<List<NPCConfig>>() ?? new List<NPCConfig>();
            }

            m_NpcManager.SpawnNPCsAsync(config).Forget();
            
            // Подписываемся на вход новых игроков
            Provider.onServerConnected += OnPlayerConnected;
        }

        protected override async UniTask OnUnloadAsync()
        {
            m_Logger.LogInformation("DynamicNPC plugin unloading...");
            
            Provider.onServerConnected -= OnPlayerConnected;
            
            if (m_Harmony != null)
            {
                m_Harmony.UnpatchAll("com.dynamicnpc.patch");
                m_Logger.LogInformation("DynamicNPC: Harmony patches unapplied.");
            }

            await m_NpcManager.DisposeAsync();
            m_Logger.LogInformation("DynamicNPC plugin unloaded!");
        }
    }
}
