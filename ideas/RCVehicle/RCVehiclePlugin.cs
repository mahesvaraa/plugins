#nullable enable
using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using OpenMod.API.Plugins;
using OpenMod.Unturned.Plugins;
using SDG.Unturned;
using Steamworks;
using UnityEngine;

[assembly: PluginMetadata("RCVehicle", DisplayName = "RCVehicle", Author = "Danil", Website = "https://github.com/danil/RCVehicle")]

namespace RCVehicle
{
    public class RCVehiclePlugin : OpenModUnturnedPlugin
    {
        public static RCVehiclePlugin Instance { get; private set; } = null!;
        public RCVehicleConfiguration Config { get; private set; } = new();

        private readonly Dictionary<ulong, RCVehicleController> _activeControllers = new();

        public RCVehiclePlugin(IServiceProvider serviceProvider) : base(serviceProvider)
        {
            Instance = this;
        }

        protected override UniTask OnLoadAsync()
        {
            Config = Configuration.Get<RCVehicleConfiguration>() ?? new RCVehicleConfiguration();
            Logger.LogInformation("RCVehicle plugin loaded successfully.");
            return UniTask.CompletedTask;
        }

        protected override UniTask OnUnloadAsync()
        {
            foreach (var kvp in _activeControllers)
            {
                if (kvp.Value != null)
                {
                    UnityEngine.Object.Destroy(kvp.Value);
                }
            }
            _activeControllers.Clear();
            Logger.LogInformation("RCVehicle plugin unloaded.");
            return UniTask.CompletedTask;
        }

        public bool IsControlling(ulong steamId)
        {
            return _activeControllers.ContainsKey(steamId);
        }

        public bool StartControl(Player player, InteractableVehicle vehicle)
        {
            ulong steamId = player.channel.owner.playerID.steamID.m_SteamID;

            if (_activeControllers.TryGetValue(steamId, out var existing))
            {
                if (existing != null)
                {
                    UnityEngine.Object.Destroy(existing);
                }
                _activeControllers.Remove(steamId);
            }

            var controller = player.gameObject.AddComponent<RCVehicleController>();
            controller.Initialize(player, vehicle, Config);
            controller.OnDisconnected += OnControllerDisconnected;

            _activeControllers[steamId] = controller;
            return true;
        }

        public bool StopControl(Player player)
        {
            ulong steamId = player.channel.owner.playerID.steamID.m_SteamID;

            if (_activeControllers.TryGetValue(steamId, out var controller))
            {
                if (controller != null)
                {
                    controller.StopControl();
                }
                _activeControllers.Remove(steamId);
                return true;
            }

            return false;
        }

        private void OnControllerDisconnected(RCVehicleController controller)
        {
            if (controller.Player != null && controller.Player.channel != null)
            {
                ulong steamId = controller.Player.channel.owner.playerID.steamID.m_SteamID;
                _activeControllers.Remove(steamId);

                ChatManager.serverSendMessage(
                    "<color=yellow>[RC]</color> Управление машиной завершено.",
                    Color.yellow,
                    toPlayer: controller.Player.channel.owner,
                    useRichTextFormatting: true);
            }
        }
    }
}
