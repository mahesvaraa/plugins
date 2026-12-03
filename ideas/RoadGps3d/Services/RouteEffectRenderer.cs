#nullable enable
using System;
using RoadGps3D.Models;
using SDG.Unturned;
using UnityEngine;

namespace RoadGps3D.Services
{
    public static class RouteEffectRenderer
    {
        public static void RenderSessionTick(ActiveGpsSession session, RoadGpsConfig config)
        {
            if (session.Player == null || session.Player.channel == null || session.Player.channel.owner == null)
                return;

            var routeAsset = config.FindRouteEffectAsset();
            var destAsset = config.FindDestinationEffectAsset();

            if (routeAsset != null && session.Waypoints.Count > 1)
            {
                if (string.Equals(config.RenderMode, "Ribbon", StringComparison.OrdinalIgnoreCase))
                {
                    RenderRibbon(session, config, routeAsset);
                }
                else
                {
                    RenderWave(session, config, routeAsset);
                }
            }

            if (destAsset != null)
            {
                RenderDestinationBeacon(session, config, destAsset);
            }
        }

        private static void RenderWave(ActiveGpsSession session, RoadGpsConfig config, EffectAsset routeAsset)
        {
            var vehicle = session.Player.movement.getVehicle();
            float speed = vehicle != null ? Mathf.Abs(vehicle.speed) : 6.0f;
            float lookAheadMeters = Mathf.Clamp(70.0f + speed * 3.5f, 70.0f, 180.0f);
            int windowPoints = Mathf.Clamp(Mathf.RoundToInt(lookAheadMeters / Mathf.Max(3.0f, config.SamplingStepMeters)), 8, 22);

            // 1. Периодическая подсветка всего видимого коридора пути (раз в 1.2 сек)
            var now = DateTime.UtcNow;
            if ((now - session.LastRibbonRenderTime).TotalSeconds >= 1.2)
            {
                session.LastRibbonRenderTime = now;
                int maxBreadcrumb = Mathf.Min(session.Waypoints.Count - 1, session.CurrentWaypointIndex + windowPoints);
                for (int i = session.CurrentWaypointIndex; i < maxBreadcrumb; i += 2)
                {
                    Vector3 pt = session.Waypoints[i];
                    Vector3 nxt = session.Waypoints[i + 1];
                    Vector3 fwd = (nxt - pt).normalized;

                    var p = new TriggerEffectParameters(routeAsset)
                    {
                        position = pt + Vector3.up * config.HeightOffset,
                        reliable = true,
                        relevantDistance = 256f
                    };
                    p.SetUniformScale(1.0f);
                    if (fwd.sqrMagnitude > 0.001f)
                    {
                        p.SetDirection(fwd);
                    }
                    p.SetRelevantPlayer(session.Player.channel.owner);
                    EffectManager.triggerEffect(p);
                }
            }

            // 2. Бегущий световой импульс (пакет из 2 точек)
            int baseIdx = session.CurrentWaypointIndex + session.WaveOffset;
            int maxWindowIdx = session.CurrentWaypointIndex + windowPoints;

            for (int step = 0; step < 2; step++)
            {
                int curIdx = baseIdx + step;
                if (curIdx >= session.Waypoints.Count - 1 || curIdx >= maxWindowIdx)
                    break;

                Vector3 p0 = session.Waypoints[curIdx];
                Vector3 p1 = session.Waypoints[curIdx + 1];
                Vector3 dir = (p1 - p0).normalized;

                var parameters = new TriggerEffectParameters(routeAsset)
                {
                    position = p0 + Vector3.up * config.HeightOffset,
                    reliable = true,
                    relevantDistance = 256f
                };
                parameters.SetUniformScale(1.2f);
                if (dir.sqrMagnitude > 0.001f)
                {
                    parameters.SetDirection(dir);
                }
                parameters.SetRelevantPlayer(session.Player.channel.owner);
                EffectManager.triggerEffect(parameters);
            }

            session.WaveOffset += 2;
            if (session.WaveOffset >= windowPoints || session.CurrentWaypointIndex + session.WaveOffset >= session.Waypoints.Count - 1)
            {
                session.WaveOffset = 0;
            }
        }

        private static void RenderRibbon(ActiveGpsSession session, RoadGpsConfig config, EffectAsset routeAsset)
        {
            var now = DateTime.UtcNow;
            if ((now - session.LastRibbonRenderTime).TotalSeconds < 1.0)
            {
                return;
            }
            session.LastRibbonRenderTime = now;

            var vehicle = session.Player.movement.getVehicle();
            float speed = vehicle != null ? Mathf.Abs(vehicle.speed) : 6.0f;
            float lookAheadMeters = Mathf.Clamp(70.0f + speed * 3.5f, 70.0f, 180.0f);
            int windowPoints = Mathf.Clamp(Mathf.RoundToInt(lookAheadMeters / Mathf.Max(3.0f, config.SamplingStepMeters)), 8, 22);

            int maxIndex = Mathf.Min(session.Waypoints.Count - 1, session.CurrentWaypointIndex + windowPoints);

            for (int i = session.CurrentWaypointIndex; i < maxIndex; i++)
            {
                Vector3 a = session.Waypoints[i];
                Vector3 b = session.Waypoints[i + 1];
                float dist = Vector3.Distance(a, b);
                if (dist < 0.5f) continue;

                Vector3 dir = (b - a).normalized;
                var parameters = new TriggerEffectParameters(routeAsset)
                {
                    position = (a + b) * 0.5f + Vector3.up * config.HeightOffset,
                    scale = new Vector3(config.ScaleX, config.ScaleY, dist),
                    reliable = true,
                    relevantDistance = 256f
                };
                if (dir.sqrMagnitude > 0.001f)
                {
                    parameters.SetDirection(dir);
                }
                parameters.SetRelevantPlayer(session.Player.channel.owner);
                EffectManager.triggerEffect(parameters);
            }
        }

        private static void RenderDestinationBeacon(ActiveGpsSession session, RoadGpsConfig config, EffectAsset destAsset)
        {
            var now = DateTime.UtcNow;
            if ((now - session.LastBeaconTime).TotalSeconds < 2.0)
            {
                return;
            }
            session.LastBeaconTime = now;

            var parameters = new TriggerEffectParameters(destAsset)
            {
                position = session.Destination + Vector3.up * 2.0f,
                reliable = true,
                relevantDistance = 512f
            };
            parameters.SetUniformScale(1.8f);
            parameters.SetRelevantPlayer(session.Player.channel.owner);
            EffectManager.triggerEffect(parameters);
        }
    }
}
