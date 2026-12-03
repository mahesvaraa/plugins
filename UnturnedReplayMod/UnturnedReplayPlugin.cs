using System;
using System.IO;
using System.Reflection;
using Autofac;
using Cysharp.Threading.Tasks;
using HarmonyLib;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using OpenMod.API.Plugins;
using OpenMod.Unturned.Plugins;
using UnturnedReplay.Configuration;
using UnturnedReplay.Network;
using UnturnedReplay.Playback;
using UnturnedReplay.Recording;

[assembly: PluginMetadata("UnturnedReplay", DisplayName = "Unturned Replay")]

namespace UnturnedReplay
{
    public class UnturnedReplayPlugin : OpenModUnturnedPlugin
    {
        public static UnturnedReplayPlugin? Instance { get; private set; }

        private readonly ILogger<UnturnedReplayPlugin> m_Logger;
        private IRingBufferRecorder? m_RingBuffer;
        private Harmony? m_Harmony;

        public string ReplaysDirectory => Path.Combine(WorkingDirectory, "Replays");

        public UnturnedReplayPlugin(
            ILogger<UnturnedReplayPlugin> logger,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_Logger = logger;
            Instance = this;
        }

        protected override UniTask OnLoadAsync()
        {
            m_Harmony = new Harmony("UnturnedReplay");
            m_Harmony.PatchAll(Assembly.GetExecutingAssembly());

            if (!Directory.Exists(ReplaysDirectory))
            {
                Directory.CreateDirectory(ReplaysDirectory);
            }

            ViewerController.Initialize();

            var config = Configuration.Get<ReplayPluginConfiguration>() ?? new ReplayPluginConfiguration();

            if (config.AutoKillcamEnabled)
            {
                m_RingBuffer = LifetimeScope.Resolve<IRingBufferRecorder>();
                m_RingBuffer.StartBuffer(config.RingBufferDurationSeconds);
                LifetimeScope.Resolve<IKillcamService>();
                m_Logger.LogInformation($"Ring buffer and Killcam service active with {config.RingBufferDurationSeconds}s duration.");
            }

            m_Logger.LogInformation("UnturnedReplay plugin loaded successfully!");
            return UniTask.CompletedTask;
        }

        protected override UniTask OnUnloadAsync()
        {
            m_RingBuffer?.StopBuffer();
            m_RingBuffer = null;

            ViewerController.Shutdown();
            NetIdBlockPool.Clear();

            m_Harmony?.UnpatchAll("UnturnedReplay");
            m_Logger.LogInformation("UnturnedReplay plugin unloaded.");
            Instance = null;
            return UniTask.CompletedTask;
        }
    }
}
