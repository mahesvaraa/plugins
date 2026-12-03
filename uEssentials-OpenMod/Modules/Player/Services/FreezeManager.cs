#nullable enable
using Cysharp.Threading.Tasks;
using OpenMod.API.Eventing;
using OpenMod.API.Ioc;
using OpenMod.API.Plugins;
using OpenMod.API;
using OpenMod.Core.Eventing;
using OpenMod.Unturned.Players;
using OpenMod.Unturned.Players.Connections.Events;
using OpenMod.Unturned.Players.Life.Events;
using OpenMod.Unturned.Players.Movement.Events;
using OpenMod.Unturned.Players.Movement;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using UEssentialsOpenMod.API;
using UEssentialsOpenMod.Modules.Player.Components;

namespace UEssentialsOpenMod.Modules.Player.Services
{
    [PluginServiceImplementation(Lifetime = ServiceLifetime.Singleton)]
    public class FreezeManager : IFreezeManager, IEventListener
    {
        private readonly HashSet<ulong> m_FrozenPlayers;
        private readonly IOpenModHost m_OpenModHost;
        private readonly object m_Lock = new object();

        public FreezeManager(IOpenModHost openModHost)
        {
            m_FrozenPlayers = new HashSet<ulong>();
            m_OpenModHost = openModHost;
        }

        public async UniTask FreezePlayerAsync(UnturnedPlayer player)
        {
            if (player == null)
            {
                return;
            }

            lock (m_Lock)
            {
                if (m_FrozenPlayers.Contains(player.SteamId.m_SteamID))
                {
                    return;
                }
                m_FrozenPlayers.Add(player.SteamId.m_SteamID);
            }

            await UniTask.SwitchToMainThread();
            player.Player.movement.sendPluginSpeedMultiplier(0);

            // Add component to handle unfreezing on disconnect/death
            if (player.Player.gameObject.GetComponent<FrozenPlayerComponent>() == null)
            {
                player.Player.gameObject.AddComponent<FrozenPlayerComponent>().Initialize(player);
            }
        }

        public async UniTask UnfreezePlayerAsync(UnturnedPlayer player)
        {
            if (player == null)
            {
                return;
            }

            lock (m_Lock)
            {
                if (!m_FrozenPlayers.Contains(player.SteamId.m_SteamID))
                {
                    return;
                }
                m_FrozenPlayers.Remove(player.SteamId.m_SteamID);
            }

            await UniTask.SwitchToMainThread();
            player.Player.movement.sendPluginSpeedMultiplier(1);

            // Remove component
            var component = player.Player.gameObject.GetComponent<FrozenPlayerComponent>();
            if (component != null)
            {
                UnityEngine.Object.Destroy(component);
            }
        }

        public bool IsFrozen(UnturnedPlayer player)
        {
            if (player == null) return false;
            lock (m_Lock)
            {
                return m_FrozenPlayers.Contains(player.SteamId.m_SteamID);
            }
        }

        public IReadOnlyCollection<ulong> GetFrozenPlayers()
        {
            lock (m_Lock)
            {
                return m_FrozenPlayers.ToList();
            }
        }

        [EventListener(Priority = EventListenerPriority.Monitor)]
        public async UniTask OnPlayerDisconnected(UnturnedPlayerDisconnectedEvent @event)
        {
            if (IsFrozen(@event.Player))
            {
                await UnfreezePlayerAsync(@event.Player);
            }
        }

        [EventListener(Priority = EventListenerPriority.Monitor)]
        public async UniTask OnPlayerDied(UnturnedPlayerDeathEvent @event)
        {
            if (IsFrozen(@event.Player))
            {
                await UnfreezePlayerAsync(@event.Player);
            }
        }

        [EventListener(Priority = EventListenerPriority.Monitor)]
        public UniTask OnPlayerTeleporting(UnturnedPlayerTeleportingEvent @event)
        {
            if (IsFrozen(@event.Player))
            {
                @event.Player.Player.movement.sendPluginSpeedMultiplier(0);
            }
            return UniTask.CompletedTask;
        }
    }
}