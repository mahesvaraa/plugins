using HarmonyLib;
using SDG.Unturned;
using System.Collections.Generic;
using System;
using System.Reflection;
using UnityEngine;

namespace OriginalArenaZone.Patches
{
    [HarmonyPatch]
    public static class InitializationPatches
    {
        [HarmonyPatch(typeof(PlayerInput), "ReceiveInputs")]
        [HarmonyPrefix]
        public static void ReceiveInputsPrefix(PlayerInput __instance)
        {
            EnsureInputInitialized(__instance);
        }

        [HarmonyPatch(typeof(PlayerInput), "FixedUpdate")]
        [HarmonyPrefix]
        public static void FixedUpdatePrefix(PlayerInput __instance)
        {
            EnsureInputInitialized(__instance);
        }

        private static void EnsureInputInitialized(PlayerInput instance)
        {
            var field = AccessTools.Field(typeof(PlayerInput), "serversidePackets");
            if (field != null && field.GetValue(instance) == null)
            {
                // Call internal InitializePlayer
                typeof(PlayerInput).GetMethod("InitializePlayer", BindingFlags.NonPublic | BindingFlags.Instance)?.Invoke(instance, null);
            }
        }

        // Fix for NRE in BoundsHistory.CalculateCharacterControllerBounds
        [HarmonyPatch]
        public static class BoundsHistoryPatches
        {
            public static MethodBase TargetMethod()
            {
                var type = typeof(PlayerInput).Assembly.GetType("SDG.Unturned.BoundsHistory");
                return AccessTools.Method(type, "AddCharacterControllerBounds");
            }

            [HarmonyPrefix]
            public static bool AddCharacterControllerBoundsPrefix(CharacterController characterController)
            {
                // If controller is null, vanilla code will crash in CalculateCharacterControllerBounds
                if (characterController == null)
                {
                    return false; // Skip the method
                }
                return true;
            }
        }

        [HarmonyPatch(typeof(PlayerSkills), "mastery")]
        [HarmonyPrefix]
        public static bool MasteryPrefix(PlayerSkills __instance, ref float __result)
        {
            if (__instance.skills == null)
            {
                // Try to initialize
                typeof(PlayerSkills).GetMethod("InitializePlayer", BindingFlags.NonPublic | BindingFlags.Instance)?.Invoke(__instance, null);
                
                // If still null, return default
                if (__instance.skills == null)
                {
                    __result = 1f;
                    return false;
                }
            }
            return true;
        }

        [HarmonyPatch(typeof(PlayerInput), "InitializePlayer")]
        [HarmonyPostfix]
        public static void PlayerInputInitializePostfix(PlayerInput __instance)
        {
            if (Provider.isServer)
            {
                var field = AccessTools.Field(typeof(PlayerInput), "serversidePackets");
                if (field != null && field.GetValue(__instance) == null)
                {
                    field.SetValue(__instance, new Queue<PlayerInputPacket>());
                }

                var boundsField = AccessTools.Field(typeof(PlayerInput), "serverBoundsHistory");
                if (boundsField != null && boundsField.GetValue(__instance) == null)
                {
                    var boundsType = typeof(PlayerInput).Assembly.GetType("SDG.Unturned.BoundsHistory");
                    if (boundsType != null)
                    {
                        var boundsInstance = Activator.CreateInstance(boundsType);
                        var expansionField = AccessTools.Field(boundsType, "expansion");
                        if (expansionField != null)
                        {
                            expansionField.SetValue(boundsInstance, 0.75f);
                        }
                        boundsField.SetValue(__instance, boundsInstance);
                    }
                }
            }
        }
    }
}
