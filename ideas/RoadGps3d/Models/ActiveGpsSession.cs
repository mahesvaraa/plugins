#nullable enable
using System;
using System.Collections.Generic;
using SDG.Unturned;
using UnityEngine;

namespace RoadGps3D.Models
{
    public class ActiveGpsSession
    {
        public ulong SteamId { get; }
        public Player Player { get; }
        public Vector3 Destination { get; set; }
        public string DestinationName { get; set; }
        public List<Vector3> Waypoints { get; set; }
        public int CurrentWaypointIndex { get; set; }
        public int WaveOffset { get; set; }
        public DateTime LastRerouteTime { get; set; }
        public DateTime LastBeaconTime { get; set; }
        public DateTime LastRibbonRenderTime { get; set; }

        public ActiveGpsSession(ulong steamId, Player player, Vector3 destination, string destinationName, List<Vector3> waypoints)
        {
            SteamId = steamId;
            Player = player;
            Destination = destination;
            DestinationName = destinationName;
            Waypoints = waypoints;
            CurrentWaypointIndex = 0;
            WaveOffset = 0;
            LastRerouteTime = DateTime.UtcNow;
            LastBeaconTime = DateTime.MinValue;
            LastRibbonRenderTime = DateTime.MinValue;
        }

        public void UpdateWaypointIndex(Vector3 playerPos)
        {
            if (Waypoints.Count == 0) return;

            int count = Waypoints.Count;
            int start = Math.Max(0, CurrentWaypointIndex - 2);
            int end = Math.Min(count - 1, CurrentWaypointIndex + 14);

            int bestIdx = CurrentWaypointIndex;
            float dx = playerPos.x - Waypoints[CurrentWaypointIndex].x;
            float dz = playerPos.z - Waypoints[CurrentWaypointIndex].z;
            float bestDistSqr = dx * dx + dz * dz;

            for (int i = start; i <= end; i++)
            {
                float curDx = playerPos.x - Waypoints[i].x;
                float curDz = playerPos.z - Waypoints[i].z;
                float distSqr = curDx * curDx + curDz * curDz;
                if (distSqr < bestDistSqr)
                {
                    bestDistSqr = distSqr;
                    bestIdx = i;
                }
            }

            CurrentWaypointIndex = bestIdx;
        }
    }
}
