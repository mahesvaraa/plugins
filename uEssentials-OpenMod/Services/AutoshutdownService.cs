using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using OpenMod.API.Ioc;
using OpenMod.API.Plugins;
using SDG.Unturned;

namespace UEssentialsOpenMod.Services
{
    [Service]
    public interface IAutoshutdownService
    {
        void StartTimer();
        void StopTimer();
    }

    [PluginServiceImplementation(Lifetime = Microsoft.Extensions.DependencyInjection.ServiceLifetime.Singleton)]
    public class AutoshutdownService : IAutoshutdownService, IDisposable
    {
        private readonly IPluginAccessor<UEssentialsOpenModPlugin> m_PluginAccessor;
        private readonly ILogger<AutoshutdownService> m_Logger;
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;
        private Timer? m_Timer;
        private DateTime m_StartTime;

        public AutoshutdownService(
            IPluginAccessor<UEssentialsOpenModPlugin> pluginAccessor,
            ILogger<AutoshutdownService> logger,
            IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer)
        {
            m_PluginAccessor = pluginAccessor;
            m_Logger = logger;
            m_StringLocalizer = stringLocalizer;
            m_StartTime = DateTime.UtcNow;
        }

        public void StartTimer()
        {
            var config = m_PluginAccessor.Instance?.Configuration.Get<UEssentialsConfiguration>();
            if (config == null || !config.Autoshutdown.Enabled)
            {
                return;
            }

            m_Logger.LogInformation($"Autoshutdown timer started. Shutdown in {config.Autoshutdown.ShutdownTime} seconds.");
            m_Timer = new Timer(CheckTimer, null, 1000, 1000);
        }

        public void StopTimer()
        {
            m_Timer?.Dispose();
            m_Timer = null;
        }

        private void CheckTimer(object? state)
        {
            var config = m_PluginAccessor.Instance?.Configuration.Get<UEssentialsConfiguration>();
            if (config == null || !config.Autoshutdown.Enabled)
            {
                StopTimer();
                return;
            }

            double elapsedSeconds = (DateTime.UtcNow - m_StartTime).TotalSeconds;
            double remainingSeconds = config.Autoshutdown.ShutdownTime - elapsedSeconds;

            if (remainingSeconds <= 0)
            {
                m_Logger.LogInformation("Autoshutdown timer reached zero. Shutting down server.");
                StopTimer();
                Provider.shutdown();
                return;
            }

            int remainingInt = (int)remainingSeconds;
            if (config.Autoshutdown.WarningTimes.Contains(remainingInt))
            {
                string timeString = TimeSpan.FromSeconds(remainingInt).ToString(@"hh\:mm\:ss");
                string message = m_StringLocalizer["AUTOSHUTDOWN_WARNING", timeString];
                
                ChatManager.say(message, ChatManager.welcomeColor);
                m_Logger.LogInformation($"Autoshutdown warning: {timeString} remaining.");
            }
        }

        public void Dispose()
        {
            StopTimer();
        }
    }
}
