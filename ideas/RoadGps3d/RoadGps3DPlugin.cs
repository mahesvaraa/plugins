#nullable enable
using System;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using OpenMod.API.Plugins;
using OpenMod.Unturned.Plugins;
using RoadGps3D.Graph;
using RoadGps3D.Models;
using RoadGps3D.Services;
using SDG.Unturned;
using Steamworks;

[assembly: PluginMetadata("RoadGps3D", DisplayName = "RoadGps3D", Author = "Danil", Website = "https://github.com/danil/RoadGps3D")]

namespace RoadGps3D
{
    public class RoadGps3DPlugin : OpenModUnturnedPlugin
    {
        public static RoadGps3DPlugin Instance { get; private set; } = null!;
        public RoadGpsConfig GpsConfig { get; private set; } = new();
        public RoadGraph Graph { get; private set; } = new();
        public IRoadGpsService GpsService { get; private set; } = null!;
        public ILogger PluginLogger => Logger;

        public RoadGps3DPlugin(IServiceProvider serviceProvider) : base(serviceProvider)
        {
            Instance = this;
        }

        protected override async UniTask OnLoadAsync()
        {
            GpsConfig = Configuration.Get<RoadGpsConfig>() ?? new RoadGpsConfig();
            Logger.LogInformation("RoadGps3D loading configuration...");

            await UniTask.SwitchToMainThread();

            GpsService = new RoadGpsService();

            Provider.onEnemyDisconnected += OnPlayerDisconnected;
            PlayerLife.onPlayerDied += OnPlayerDied;

            if (Level.isLoaded)
            {
                RebuildGraph();
            }
            else
            {
                Level.onLevelLoaded += OnLevelLoaded;
                Logger.LogInformation("RoadGps3D: Waiting for level to load before building road graph...");
            }
        }

        private void OnPlayerDisconnected(SteamPlayer steamPlayer)
        {
            if (steamPlayer?.playerID?.steamID != null)
            {
                GpsService.StopGps(steamPlayer.playerID.steamID.m_SteamID);
            }
        }

        private void OnPlayerDied(PlayerLife sender, EDeathCause cause, ELimb limb, CSteamID instigator)
        {
            if (sender?.player?.channel?.owner?.playerID?.steamID != null)
            {
                GpsService.StopGps(sender.player.channel.owner.playerID.steamID.m_SteamID);
            }
        }

        private void OnLevelLoaded(int level)
        {
            UniTask.Void(async () =>
            {
                await UniTask.SwitchToMainThread();
                RebuildGraph();
            });
        }

        public void RebuildGraph()
        {
            try
            {
                var stopwatch = System.Diagnostics.Stopwatch.StartNew();
                Graph = RoadGraphBuilder.Build(GpsConfig);
                stopwatch.Stop();

                Logger.LogInformation(
                    "RoadGps3D: Built road graph in {Elapsed} ms. Roads: {Roads}, Nodes: {Nodes}, Edges: {Edges}, Intersections: {Intersections}",
                    stopwatch.ElapsedMilliseconds,
                    Graph.RoadCount,
                    Graph.NodeCount,
                    Graph.EdgeCount,
                    Graph.IntersectionCount
                );
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "RoadGps3D: Failed to build road graph");
            }
        }

        protected override UniTask OnUnloadAsync()
        {
            Level.onLevelLoaded -= OnLevelLoaded;
            Provider.onEnemyDisconnected -= OnPlayerDisconnected;
            PlayerLife.onPlayerDied -= OnPlayerDied;

            if (GpsService is IDisposable disposable)
            {
                disposable.Dispose();
            }

            Graph.Clear();
            Logger.LogInformation("RoadGps3D plugin unloaded.");
            return UniTask.CompletedTask;
        }
    }
}
