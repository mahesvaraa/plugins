using HarmonyLib;
using SDG.Unturned;
using UnityEngine;
using System.Reflection;
using System.Collections.Generic;

namespace OriginalArenaZone.Patches
{
    [HarmonyPatch(typeof(LevelManager))]
    public static class LevelManagerPatches
    {
        private static FieldInfo _arenaCurrentCenterField = AccessTools.Field(typeof(LevelManager), "_arenaCurrentCenter");
        private static FieldInfo _arenaCurrentRadiusField = AccessTools.Field(typeof(LevelManager), "_arenaCurrentRadius");
        private static FieldInfo _arenaTargetCenterField = AccessTools.Field(typeof(LevelManager), "_arenaTargetCenter");
        private static FieldInfo _arenaTargetRadiusField = AccessTools.Field(typeof(LevelManager), "_arenaTargetRadius");
        private static FieldInfo _arenaCompactorSpeedField = AccessTools.Field(typeof(LevelManager), "_arenaCompactorSpeed");
        private static FieldInfo _arenaCurrentAreaField = AccessTools.Field(typeof(LevelManager), "arenaCurrentArea");
        private static FieldInfo _arenaTargetAreaField = AccessTools.Field(typeof(LevelManager), "arenaTargetArea");
        private static FieldInfo _sendArenaOriginField = AccessTools.Field(typeof(LevelManager), "SendArenaOrigin");
        private static FieldInfo _airdropsField = AccessTools.Field(typeof(LevelManager), "airdrops");

        [HarmonyPatch("onLevelLoaded")]
        [HarmonyPostfix]
        public static void OnLevelLoadedPostfix()
        {
            if (LevelManager.levelType != ELevelType.ARENA)
            {
                // Ensure airdrops list is initialized to prevent NullReferenceException in FixedUpdate
                if (_airdropsField.GetValue(null) == null)
                {
                    _airdropsField.SetValue(null, new List<AirdropInfo>());
                }

                // Force arenaInit on clients to create the visual objects
                if (!Dedicator.IsDedicatedServer)
                {
                    typeof(LevelManager).GetMethod("arenaInit", BindingFlags.NonPublic | BindingFlags.Instance)?.Invoke(LevelManager.instance, null);
                }
            }
        }

        [HarmonyPatch("Update")]
        [HarmonyPrefix]
        public static bool UpdatePrefix()
        {
            if (LevelManager.levelType != ELevelType.ARENA)
            {
                // We want to run arenaTick but NOT the rest of Update if it's not ARENA
                // However, Unturned's Update has other things like airdrop logic.
                // Let's just run the visual part of arenaTick manually.
                
                if (!Dedicator.IsDedicatedServer)
                {
                    var currentArea = (Transform)_arenaCurrentAreaField.GetValue(null);
                    var targetArea = (Transform)_arenaTargetAreaField.GetValue(null);

                    if (currentArea != null)
                    {
                        currentArea.position = LevelManager.arenaCurrentCenter;
                        float radius = LevelManager.arenaCurrentRadius;
                        currentArea.localScale = new Vector3(radius, 300f, radius);
                    }
                    if (targetArea != null)
                    {
                        targetArea.position = LevelManager.arenaTargetCenter;
                        float radius = LevelManager.arenaTargetRadius;
                        targetArea.localScale = new Vector3(radius, 300f, radius);
                    }
                }

                // If we return true, it will run the original Update, which is fine because 
                // most of it is wrapped in levelType == ARENA checks anyway.
                // BUT! arenaTick() itself is called at the end of Update only if levelType == ARENA.
                // So we don't need to block Update, we just need to ensure visuals are updated.
                return true;
            }
            return true;
        }

        [HarmonyPatch("arenaTick")]
        [HarmonyPrefix]
        public static bool ArenaTickPrefix()
        {
            if (LevelManager.levelType != ELevelType.ARENA)
            {
                if (!Dedicator.IsDedicatedServer)
                {
                    // Client-side visual update logic from vanilla arenaTick
                    Transform currentArea = (Transform)_arenaCurrentAreaField.GetValue(null);
                    if (currentArea != null)
                    {
                        currentArea.position = LevelManager.arenaCurrentCenter;
                        currentArea.localScale = new Vector3(LevelManager.arenaCurrentRadius, 300f, LevelManager.arenaCurrentRadius);
                    }

                    Transform targetArea = (Transform)_arenaTargetAreaField.GetValue(null);
                    if (targetArea != null)
                    {
                        targetArea.position = LevelManager.arenaTargetCenter;
                        targetArea.localScale = new Vector3(LevelManager.arenaTargetRadius, 300f, LevelManager.arenaTargetRadius);
                    }
                }
                
                // Skip the rest of vanilla arenaTick (shrinking logic and server state machine)
                return false;
            }
            return true;
        }

        [HarmonyPatch("arenaInit")]
        [HarmonyPrefix]
        public static bool ArenaInitPrefix()
        {
            // On server, we only want arenaInit to run if it's an actual Arena map
            // to avoid resetting our custom zone values or starting the state machine.
            if (Provider.isServer && LevelManager.levelType != ELevelType.ARENA)
            {
                return false;
            }
            return true;
        }

        [HarmonyPatch("SendInitialGlobalState")]
        [HarmonyPostfix]
        public static void SendInitialGlobalStatePostfix(SteamPlayer client)
        {
            if (LevelManager.levelType != ELevelType.ARENA)
            {
                // Manually send the arena origin to the new client
                var sendArenaOrigin = _sendArenaOriginField.GetValue(null);
                if (sendArenaOrigin != null)
                {
                    // Find the Invoke method that takes 10 parameters (reliability, connection, 8 args)
                    var methods = sendArenaOrigin.GetType().GetMethods(BindingFlags.Public | BindingFlags.Instance);
                    MethodInfo invokeMethod = null;
                    foreach (var m in methods)
                    {
                        if (m.Name == "Invoke")
                        {
                            var parameters = m.GetParameters();
                            // We are looking for the overload that takes ITransportConnection (length 10)
                            // There's another one that takes IEnumerable<ITransportConnection>
                            if (parameters.Length == 10 && parameters[1].ParameterType.Name == "ITransportConnection")
                            {
                                invokeMethod = m;
                                break;
                            }
                        }
                    }

                    if (invokeMethod != null)
                    {
                        invokeMethod.Invoke(sendArenaOrigin, new object[] 
                        { 
                            SDG.NetTransport.ENetReliability.Reliable, 
                            client.transportConnection, 
                            LevelManager.arenaCurrentCenter, 
                            LevelManager.arenaCurrentRadius, 
                            LevelManager.arenaCurrentCenter, 
                            LevelManager.arenaCurrentRadius, 
                            LevelManager.arenaTargetCenter, 
                            LevelManager.arenaTargetRadius, 
                            LevelManager.arenaCompactorSpeed, 
                            (byte)0 
                        });
                    }
                }
            }
        }
    }
}
