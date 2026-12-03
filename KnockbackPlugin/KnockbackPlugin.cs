using System;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Logging;
using OpenMod.API.Plugins;
using OpenMod.Unturned.Plugins;
using SDG.Unturned;
using UnityEngine;

[assembly: PluginMetadata("KnockbackPlugin", DisplayName = "Knockback Plugin", Author = "YourName")]

namespace KnockbackPlugin
{
    public class KnockbackPlugin : OpenModUnturnedPlugin
    {
        private readonly ILogger<KnockbackPlugin> m_Logger;
        private KnockbackHandler m_KnockbackHandler;
        private GameObject m_HandlerGameObject;

        public KnockbackPlugin(
            ILogger<KnockbackPlugin> logger,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_Logger = logger;
        }

        protected override UniTask OnLoadAsync()
        {
            m_Logger.LogInformation("Knockback plugin loaded!");
            
            // Создаем GameObject для нашего компонента
            m_HandlerGameObject = new GameObject("KnockbackHandler");
            m_HandlerGameObject.AddComponent<KnockbackHandler>();
            
            // Находим компонент и инициализируем его
            m_KnockbackHandler = m_HandlerGameObject.GetComponent<KnockbackHandler>();
            m_KnockbackHandler.Initialize(m_Logger);
            
            // Не уничтожаем при загрузке новой сцены
            GameObject.DontDestroyOnLoad(m_HandlerGameObject);
            
            return UniTask.CompletedTask;
        }

        protected override UniTask OnUnloadAsync()
        {
            m_Logger.LogInformation("Knockback plugin unloaded!");
            
            if (m_KnockbackHandler != null)
            {
                UnityEngine.Object.Destroy(m_KnockbackHandler);
            }
            
            if (m_HandlerGameObject != null)
            {
                UnityEngine.Object.Destroy(m_HandlerGameObject);
            }
            
            return UniTask.CompletedTask;
        }
    }
}
