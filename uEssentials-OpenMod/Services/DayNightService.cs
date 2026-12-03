#nullable enable
using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using OpenMod.API.Eventing;
using OpenMod.API.Ioc;
using OpenMod.API.Plugins;
using OpenMod.Unturned.Events;
using OpenMod.Unturned.Level.Events;
using SDG.Unturned;
using Cysharp.Threading.Tasks;

namespace UEssentialsOpenMod.Services
{
    [Service]
    public interface IDayNightService
    {
        void ApplySettings(bool isInitialLoad = false);
    }

    [PluginServiceImplementation(Lifetime = Microsoft.Extensions.DependencyInjection.ServiceLifetime.Singleton)]
    public class DayNightService : IDayNightService, IEventListener<UnturnedLevelLoadedEvent>, IDisposable
    {
        private readonly IPluginAccessor<UEssentialsOpenModPlugin> m_PluginAccessor;
        private readonly ILogger<DayNightService> m_Logger;
        private CancellationTokenSource? m_CancellationTokenSource;
        private bool m_IsDisposed;

        public DayNightService(IPluginAccessor<UEssentialsOpenModPlugin> pluginAccessor, ILogger<DayNightService> logger)
        {
            m_PluginAccessor = pluginAccessor;
            m_Logger = logger;
            m_CancellationTokenSource = new CancellationTokenSource();
            
            // Start enforcement loop
            EnforceSettingsLoop(m_CancellationTokenSource.Token).Forget();
        }

        public void ApplySettings(bool isInitialLoad = false)
        {
            var config = m_PluginAccessor.Instance?.Configuration.Get<UEssentialsConfiguration>();
            if (config == null || !config.DayNightCycle.Enabled)
            {
                return;
            }

            // Enforce Cycle Length
            if (LightingManager.cycle != config.DayNightCycle.CycleLength)
            {
                LightingManager.cycle = config.DayNightCycle.CycleLength;
            }

            // Enforce Day/Night Ratio (Bias) only on initial load to avoid freezing time
            if (isInitialLoad && Math.Abs(LevelLighting.bias - config.DayNightCycle.DayRatio) > 0.01f)
            {
                 LevelLighting.bias = config.DayNightCycle.DayRatio;
            }
        }

        public Task HandleEventAsync(object? sender, UnturnedLevelLoadedEvent @event)
        {
            ApplySettings(true);
            return Task.CompletedTask;
        }

        private async UniTaskVoid EnforceSettingsLoop(CancellationToken cancellationToken)
        {
            await UniTask.SwitchToMainThread();
            
            while (!cancellationToken.IsCancellationRequested && !m_IsDisposed)
            {
                if (Level.isLoaded)
                {
                    ApplySettings(false);
                }
                
                // Check every 10 seconds to ensure it persists
                await UniTask.Delay(TimeSpan.FromSeconds(10), cancellationToken: cancellationToken);
            }
        }

        public void Dispose()
        {
            if (m_IsDisposed) return;
            m_IsDisposed = true;
            m_CancellationTokenSource?.Cancel();
            m_CancellationTokenSource?.Dispose();
        }
    }
}
