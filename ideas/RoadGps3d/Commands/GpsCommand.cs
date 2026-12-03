#nullable enable
using System;
using System.Globalization;
using Cysharp.Threading.Tasks;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using SDG.Unturned;
using UnityEngine;

namespace RoadGps3D.Commands
{
    [Command("gps")]
    [CommandAlias("roadgps")]
    [CommandAlias("navi")]
    [CommandDescription("3D GPS навигация по дорогам до метки на карте, города или координат")]
    [CommandSyntax("[город | x z | stop | debug | rebuild]")]
    public class GpsCommand : UnturnedCommand
    {
        public GpsCommand(IServiceProvider serviceProvider) : base(serviceProvider)
        {
        }

        protected override async UniTask OnExecuteAsync()
        {
            if (Context.Actor is not UnturnedUser user)
            {
                await Context.Actor.PrintMessageAsync("Команда доступна только для игроков на сервере.");
                return;
            }

            await UniTask.SwitchToMainThread();

            var player = user.Player.Player;
            ulong steamId = player.channel.owner.playerID.steamID.m_SteamID;
            var plugin = RoadGps3DPlugin.Instance;
            var gpsService = plugin.GpsService;

            // 1. /gps (без аргументов) — навигация до маркера на карте
            if (Context.Parameters.Length == 0)
            {
                if (player.quests.isMarkerPlaced)
                {
                    Vector3 markerPos = player.quests.markerPosition;
                    gpsService.StartGps(player, markerPos, "Метка на карте", out string _);
                }
                else
                {
                    await user.PrintMessageAsync("<color=yellow>[GPS]</color> Поставьте метку на карте (клавиша <b>M</b>) и повторите команду <b>/gps</b>.");
                    await user.PrintMessageAsync("<color=yellow>[GPS]</color> Либо укажите локацию: <b>/gps <название></b> или <b>/gps <x> <z></b>.");
                }
                return;
            }

            string firstArg = Context.Parameters[0];

            // 2. /gps stop | off | cancel
            if (string.Equals(firstArg, "stop", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(firstArg, "off", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(firstArg, "cancel", StringComparison.OrdinalIgnoreCase))
            {
                if (gpsService.HasActiveSession(steamId))
                {
                    gpsService.StopGps(steamId);
                }
                else
                {
                    await user.PrintMessageAsync("<color=yellow>[GPS]</color> У вас нет активной навигации.");
                }
                return;
            }

            // 3. /gps debug (статистика графа и эффектов)
            if (string.Equals(firstArg, "debug", StringComparison.OrdinalIgnoreCase))
            {
                var graph = plugin.Graph;
                var routeAsset = plugin.GpsConfig.FindRouteEffectAsset();
                var destAsset = plugin.GpsConfig.FindDestinationEffectAsset();

                await user.PrintMessageAsync($"<color=#00FFFF>[GPS Debug]</color> Дорог: <b>{graph.RoadCount}</b> | Узлов: <b>{graph.NodeCount}</b> | Рёбер: <b>{graph.EdgeCount}</b> | Перекрёстков: <b>{graph.IntersectionCount}</b>");
                await user.PrintMessageAsync($"<color=#00FFFF>[GPS Debug]</color> Эффект маршрута: <b>{(routeAsset != null ? routeAsset.FriendlyName ?? routeAsset.name : "<color=red>НЕ НАЙДЕН</color>")}</b>");
                await user.PrintMessageAsync($"<color=#00FFFF>[GPS Debug]</color> Эффект цели: <b>{(destAsset != null ? destAsset.FriendlyName ?? destAsset.name : "<color=red>НЕ НАЙДЕН</color>")}</b>");

                var curSession = gpsService.GetSession(steamId);
                if (curSession != null)
                {
                    await user.PrintMessageAsync($"<color=#00FF88>[GPS Debug]</color> Ваша сессия: {curSession.DestinationName}, Точек: {curSession.Waypoints.Count}, Текущий индекс: {curSession.CurrentWaypointIndex}");
                }
                return;
            }

            // 4. /gps rebuild (перестроение графа администратором)
            if (string.Equals(firstArg, "rebuild", StringComparison.OrdinalIgnoreCase))
            {
                plugin.RebuildGraph();
                await user.PrintMessageAsync($"<color=#00FF88>[GPS]</color> Граф дорог перестроен! Узлов: {plugin.Graph.NodeCount}, Рёбер: {plugin.Graph.EdgeCount}.");
                return;
            }

            // 5. /gps <x> <z> (координаты)
            if (Context.Parameters.Length >= 2 &&
                float.TryParse(Context.Parameters[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float x) &&
                float.TryParse(Context.Parameters[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float z))
            {
                Vector3 targetPos = new Vector3(x, LevelGround.getHeight(new Vector3(x, 0, z)), z);
                gpsService.StartGps(player, targetPos, $"Координаты ({x:F0}, {z:F0})", out string _);
                return;
            }

            // 6. /gps <название локации> (поиск города / объекта на карте)
            string query = string.Join(" ", Context.Parameters);
            Vector3? targetLocation = null;
            string matchedName = string.Empty;

            // Сначала проверяем современный Devkit LocationNodeSystem
            var devkitSystem = LocationDevkitNodeSystem.Get();
            if (devkitSystem != null)
            {
                var allDevkitNodes = devkitSystem.GetAllNodes();
                if (allDevkitNodes != null)
                {
                    foreach (var node in allDevkitNodes)
                    {
                        if (string.IsNullOrEmpty(node.locationName)) continue;

                        if (string.Equals(node.locationName, query, StringComparison.OrdinalIgnoreCase))
                        {
                            targetLocation = node.transform.position;
                            matchedName = node.locationName;
                            break;
                        }

                        if (node.locationName.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 && targetLocation == null)
                        {
                            targetLocation = node.transform.position;
                            matchedName = node.locationName;
                        }
                    }
                }
            }

            // Fallback на классический LevelNodes.nodes для старых карт
            if (targetLocation == null)
            {
#pragma warning disable CS0618
                if (LevelNodes.nodes != null)
                {
                    foreach (var node in LevelNodes.nodes)
                    {
                        if (node is LocationNode loc && !string.IsNullOrEmpty(loc.name))
                        {
                            if (string.Equals(loc.name, query, StringComparison.OrdinalIgnoreCase))
                            {
                                targetLocation = loc.point;
                                matchedName = loc.name;
                                break;
                            }

                            if (loc.name.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 && targetLocation == null)
                            {
                                targetLocation = loc.point;
                                matchedName = loc.name;
                            }
                        }
                    }
                }
#pragma warning restore CS0618
            }

            if (targetLocation.HasValue)
            {
                gpsService.StartGps(player, targetLocation.Value, matchedName, out string _);
            }
            else
            {
                await user.PrintMessageAsync($"<color=red>[GPS]</color> Локация \"{query}\" не найдена на текущей карте.");
            }
        }
    }
}
