using SDG.Unturned;
using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using SDG.NetTransport;
using SDG.NetPak;
using System.Reflection;
using HarmonyLib;

namespace OriginalArenaZone.Components
{
    public class ZoneController : MonoBehaviour
    {
        public Vector3 Center { get; set; } = Vector3.zero;
        public float Radius { get; set; } = 1000f;
        public bool IsActive { get; set; } = false;

        private float _lastNetworkTime = 0f;
        private const float NETWORK_INTERVAL = 1.0f; // Update more frequently for smooth visuals

        private static FieldInfo _arenaCurrentCenterField = AccessTools.Field(typeof(LevelManager), "_arenaCurrentCenter");
        private static FieldInfo _arenaCurrentRadiusField = AccessTools.Field(typeof(LevelManager), "_arenaCurrentRadius");
        private static FieldInfo _arenaTargetCenterField = AccessTools.Field(typeof(LevelManager), "_arenaTargetCenter");
        private static FieldInfo _arenaTargetRadiusField = AccessTools.Field(typeof(LevelManager), "_arenaTargetRadius");

        private void Update()
        {
            if (!IsActive) return;

            // Sync with LevelManager fields on server so they can be sent to new clients
            _arenaCurrentCenterField.SetValue(null, Center);
            _arenaCurrentRadiusField.SetValue(null, Radius);
            _arenaTargetCenterField.SetValue(null, Center);
            _arenaTargetRadiusField.SetValue(null, Radius);

            // Update clients periodically
            if (Time.time - _lastNetworkTime > NETWORK_INTERVAL)
            {
                _lastNetworkTime = Time.time;
                UpdateClients();
            }
        }

        public void UpdateClients()
        {
            if (!IsActive) return;

            // Broadcast the original Arena RPC to all clients
            // This will trigger the visual update on clients thanks to our Harmony patches
            LevelManager.SendArenaOrigin.Invoke(
                SDG.NetTransport.ENetReliability.Reliable, 
                Provider.GatherRemoteClientConnections(), 
                Center, 
                Radius, 
                Center, 
                Radius, 
                Center, 
                Radius, 
                0f, 
                (byte)0
            );
        }

        public void StartZone(Vector3 center, float radius)
        {
            Center = center;
            Radius = radius;
            IsActive = true;
            
            UpdateClients();
        }

        public void StopZone()
        {
            IsActive = false;
            
            // Reset fields
            _arenaCurrentCenterField.SetValue(null, Vector3.zero);
            _arenaCurrentRadiusField.SetValue(null, 0f);
            _arenaTargetCenterField.SetValue(null, Vector3.zero);
            _arenaTargetRadiusField.SetValue(null, 0f);

            // Reset zone on clients
            LevelManager.SendArenaOrigin.Invoke(
                SDG.NetTransport.ENetReliability.Reliable, 
                Provider.GatherRemoteClientConnections(), 
                Vector3.zero, 
                0f, 
                Vector3.zero, 
                0f, 
                Vector3.zero, 
                0f, 
                0f, 
                (byte)0
            );
        }
    }
}
