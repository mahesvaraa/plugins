#nullable enable
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Logging;
using RoadGps3D.Graph;
using RoadGps3D.Models;
using SDG.Unturned;
using UnityEngine;

namespace RoadGps3D.Services
{
    public class RoadGpsService : IRoadGpsService, IDisposable
    {
        private readonly ConcurrentDictionary<ulong, ActiveGpsSession> _sessions = new();
        private readonly CancellationTokenSource _cts = new();

        public RoadGpsService()
        {
            StartRenderLoop();
        }

        public bool StartGps(Player player, Vector3 destination, string destinationName, out string message)
        {
            message = string.Empty;

            if (player == null || player.life == null || player.life.isDead)
            {
                message = "Игрок недоступен или мертв.";
                return false;
            }

            var plugin = RoadGps3DPlugin.Instance;
            if (plugin.Graph.NodeCount == 0)
            {
                plugin.RebuildGraph();
            }

            Vector3 playerPos = player.transform.position;
            var waypoints = AStarPathfinder.BuildRoute(
                plugin.Graph,
                playerPos,
                destination,
                plugin.GpsConfig,
                out string? statusMessage
            );

            if (waypoints.Count < 2)
            {
                message = "Не удалось построить маршрут до указанной цели.";
                return false;
            }

            ulong steamId = player.channel.owner.playerID.steamID.m_SteamID;
            var session = new ActiveGpsSession(steamId, player, destination, destinationName, waypoints);
            _sessions[steamId] = session;

            ChatManager.serverSendMessage(
                $"<color=#00FF88>[GPS]</color> Маршрут до <color=yellow>{destinationName}</color> построен! Дистанция: <b>{Vector3.Distance(playerPos, destination):F0}м</b>",
                Color.white,
                toPlayer: player.channel.owner,
                useRichTextFormatting: true
            );

            if (!string.IsNullOrEmpty(statusMessage))
            {
                ChatManager.serverSendMessage(
                    $"<color=yellow>[GPS]</color> {statusMessage}",
                    Color.yellow,
                    toPlayer: player.channel.owner,
                    useRichTextFormatting: true
                );
            }

            message = $"Маршрут до {destinationName} успешно активирован.";
            return true;
        }

        public bool StopGps(ulong steamId)
        {
            if (_sessions.TryRemove(steamId, out var session))
            {
                if (session.Player != null && session.Player.channel?.owner != null)
                {
                    ChatManager.serverSendMessage(
                        "<color=#FF4444>[GPS]</color> Навигация отключена.",
                        Color.white,
                        toPlayer: session.Player.channel.owner,
                        useRichTextFormatting: true
                    );
                }
                return true;
            }

            return false;
        }

        public ActiveGpsSession? GetSession(ulong steamId)
        {
            _sessions.TryGetValue(steamId, out var session);
            return session;
        }

        public bool HasActiveSession(ulong steamId)
        {
            return _sessions.ContainsKey(steamId);
        }

        public void ClearAll()
        {
            _sessions.Clear();
        }

        private void StartRenderLoop()
        {
            UniTask.Void(async () =>
            {
                while (!_cts.IsCancellationRequested)
                {
                    try
                    {
                        var plugin = RoadGps3DPlugin.Instance;
                        int delayMs = plugin != null ? Mathf.Max(50, plugin.GpsConfig.RenderIntervalMs) : 140;

                        await UniTask.Delay(delayMs, cancellationToken: _cts.Token);
                        await UniTask.SwitchToMainThread(_cts.Token);

                        ProcessSessionsTick();
                    }
                    catch (OperationCanceledException)
                    {
                        break;
                    }
                    catch (Exception ex)
                    {
                        RoadGps3DPlugin.Instance?.PluginLogger.LogError(ex, "RoadGps3D: Ошибка в тике цикла навигации");
                    }
                }
            });
        }

        private void ProcessSessionsTick()
        {
            if (_sessions.IsEmpty) return;

            var plugin = RoadGps3DPlugin.Instance;
            if (plugin == null) return;

            var config = plugin.GpsConfig;
            var toRemove = new List<ulong>();

            foreach (var kvp in _sessions)
            {
                var session = kvp.Value;
                var player = session.Player;

                // Проверка доступности игрока
                if (player == null || player.life == null || player.life.isDead ||
                    player.channel == null || player.channel.owner == null)
                {
                    toRemove.Add(kvp.Key);
                    continue;
                }

                Vector3 playerPos = player.transform.position;

                // 1. Проверка прибытия
                float distToDest = Vector3.Distance(playerPos, session.Destination);
                if (distToDest <= config.ArrivalRadius)
                {
                    ChatManager.serverSendMessage(
                        $"<color=#00FF88>[GPS]</color> Вы прибыли в пункт назначения: <b>{session.DestinationName}</b>!",
                        Color.white,
                        toPlayer: player.channel.owner,
                        useRichTextFormatting: true
                    );
                    toRemove.Add(kvp.Key);
                    continue;
                }

                // 2. Обновление текущего сегмента маршрута
                session.UpdateWaypointIndex(playerPos);

                // 3. Проверка съезда с маршрута и автоперестроение
                if (session.CurrentWaypointIndex < session.Waypoints.Count)
                {
                    Vector3 currentWp = session.Waypoints[session.CurrentWaypointIndex];
                    float diffX = playerPos.x - currentWp.x;
                    float diffZ = playerPos.z - currentWp.z;
                    float distToCurrentWp = Mathf.Sqrt(diffX * diffX + diffZ * diffZ);

                    if (distToCurrentWp > config.OffRouteDistance)
                    {
                        var now = DateTime.UtcNow;
                        if ((now - session.LastRerouteTime).TotalSeconds >= config.RerouteCooldownSeconds)
                        {
                            var newWaypoints = AStarPathfinder.BuildRoute(
                                plugin.Graph,
                                playerPos,
                                session.Destination,
                                config,
                                out _
                            );

                            if (newWaypoints.Count >= 2)
                            {
                                session.Waypoints = newWaypoints;
                                session.CurrentWaypointIndex = 0;
                                session.WaveOffset = 0;
                                session.LastRerouteTime = now;

                                ChatManager.serverSendMessage(
                                    "<color=yellow>[GPS]</color> Маршрут автоматически перестроен.",
                                    Color.yellow,
                                    toPlayer: player.channel.owner,
                                    useRichTextFormatting: true
                                );
                            }
                        }
                    }
                }

                // 4. Отрисовка эффектов
                RouteEffectRenderer.RenderSessionTick(session, config);
            }

            for (int i = 0; i < toRemove.Count; i++)
            {
                _sessions.TryRemove(toRemove[i], out _);
            }
        }

        public void Dispose()
        {
            _cts.Cancel();
            _cts.Dispose();
            _sessions.Clear();
        }
    }
}
