using HarmonyLib;
using SDG.Unturned;
using UnityEngine;
using GrapplingRod.Components;
using System.Reflection;
using SDG.NetTransport;
using System.Linq;

namespace GrapplingRod.Patches
{
    [HarmonyPatch(typeof(UseableFisher))]
    public static class UseableFisherPatches
    {
        private static bool IsGrapplingRod(ItemAsset asset)
        {
            if (asset == null) return false;
            
            var config = GrapplingRodPlugin.Instance?.ConfigurationInstance;
            if (config != null)
            {
                if (config.AllowedItemIds != null && config.AllowedItemIds.Contains(asset.id))
                {
                    return true;
                }
                
                if (config.AllowedItemNames != null && config.AllowedItemNames.Any(name => asset.itemName.IndexOf(name, System.StringComparison.OrdinalIgnoreCase) >= 0))
                {
                    return true;
                }
            }

            // Проверка по типу ассета или по свойству 'useable'
            bool isFisher = asset is ItemFisherAsset || (asset.useable != null && asset.useable.Equals("Fisher", System.StringComparison.OrdinalIgnoreCase));
            return isFisher;
        }

        private static void ResetStates(UseableFisher instance)
        {
            try
            {
                var flags = BindingFlags.Instance | BindingFlags.NonPublic;
                typeof(UseableFisher).GetField("isFishing", flags)?.SetValue(instance, false);
                typeof(UseableFisher).GetField("isReeling", flags)?.SetValue(instance, true); // Блокируем новые действия на время
                typeof(UseableFisher).GetField("isCasting", flags)?.SetValue(instance, false);
                typeof(UseableFisher).GetField("isBobbing", flags)?.SetValue(instance, false);
                typeof(UseableFisher).GetField("isStrengthening", flags)?.SetValue(instance, false);
                typeof(UseableFisher).GetField("startedReel", flags)?.SetValue(instance, Time.realtimeSinceStartup); // Запоминаем время начала "сматывания"
                instance.player.equipment.isBusy = true; // Игрок занят сматыванием
            }
            catch (System.Exception ex)
            {
                GrapplingRodPlugin.Log($"[Grapple] Error resetting states: {ex.Message}");
            }
        }

        [HarmonyPatch("tick")]
        [HarmonyPrefix]
        public static bool TickPrefix(UseableFisher __instance)
        {
            if (__instance.player == null) return true;
            if (IsGrapplingRod(__instance.player.equipment.asset))
            {
                var flags = BindingFlags.Instance | BindingFlags.NonPublic;
                
                // Проверяем, нужно ли разблокировать игрока после сматывания или заброса
                bool isReeling = (bool)(typeof(UseableFisher).GetField("isReeling", flags)?.GetValue(__instance) ?? false);
                bool isCasting = (bool)(typeof(UseableFisher).GetField("isCasting", flags)?.GetValue(__instance) ?? false);
                
                if (isReeling || isCasting)
                {
                    float startedTime = (float)(typeof(UseableFisher).GetField(isReeling ? "startedReel" : "startedCast", flags)?.GetValue(__instance) ?? 0f);
                    if (Time.realtimeSinceStartup - startedTime > 0.5f) // Полликунды задержки
                    {
                        typeof(UseableFisher).GetField(isReeling ? "isReeling" : "isCasting", flags)?.SetValue(__instance, false);
                        __instance.player.equipment.isBusy = false;
                        GrapplingRodPlugin.Log($"[Grapple] {(isReeling ? "Reeling" : "Casting")} finished, player unblocked");
                    }
                }
                
                return false; // Блокируем ванильный тик
            }
            return true;
        }

        [HarmonyPatch("stopPrimary")]
        [HarmonyPrefix]
        public static bool StopPrimaryPrefix(UseableFisher __instance)
        {
            if (__instance.player == null) return true;
            
            bool isGrapple = IsGrapplingRod(__instance.player.equipment.asset);
            if (!isGrapple) return true;

            if (Provider.isServer)
            {
                var flags = BindingFlags.Instance | BindingFlags.NonPublic;
                var isStrengtheningField = typeof(UseableFisher).GetField("isStrengthening", flags);
                bool isStrengthening = (bool)(isStrengtheningField?.GetValue(__instance) ?? false);

                GrapplingRodPlugin.Log($"[Grapple] StopPrimary: Player={__instance.player.name}, isStrengthening={isStrengthening}");

                if (isStrengthening)
                {
                    isStrengtheningField?.SetValue(__instance, false);
                    typeof(UseableFisher).GetField("isCasting", flags)?.SetValue(__instance, true);
                    typeof(UseableFisher).GetField("isFishing", flags)?.SetValue(__instance, true);
                    typeof(UseableFisher).GetField("startedCast", flags)?.SetValue(__instance, Time.realtimeSinceStartup);
                    __instance.player.equipment.isBusy = true;

                    var bobberTransformField = typeof(UseableFisher).GetField("bobberTransform", flags);
                    Transform oldBobber = (Transform)bobberTransformField?.GetValue(__instance);
                    if (oldBobber != null)
                    {
                        UnityEngine.Object.Destroy(oldBobber.gameObject);
                        bobberTransformField.SetValue(__instance, null);
                    }
                    
                    Vector3 position = __instance.player.look.aim.position;
                    Vector3 forward = __instance.player.look.aim.forward;
                    
                    if (Physics.Raycast(new Ray(position, forward), out var hitInfo, 1.5f, RayMasks.DAMAGE_SERVER))
                    {
                        position += forward * (hitInfo.distance - 0.5f);
                    }
                    else
                    {
                        position += forward;
                    }

                    GameObject bobberGO = new GameObject("ServerGrappleBob");
                    bobberGO.transform.position = position;
                    bobberGO.transform.rotation = Quaternion.identity;
                    
                    var rb = bobberGO.AddComponent<Rigidbody>();
                    var sphere = bobberGO.AddComponent<SphereCollider>();
                    sphere.radius = 0.5f;
                    
                    var config = GrapplingRodPlugin.Instance?.ConfigurationInstance ?? new GrapplingRodConfiguration();
                    rb.mass = config.BobberMass;
                    rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
                    rb.useGravity = true;

                    var grapple = bobberGO.AddComponent<GrappleBobber>();
                    grapple.Owner = __instance.player;

                    bobberTransformField.SetValue(__instance, bobberGO.transform);

                    var bobberRigidbodyField = typeof(UseableFisher).GetField("bobberRigidbody", flags);
                    bobberRigidbodyField?.SetValue(__instance, rb);

                    float strengthMultiplier = (float)(typeof(UseableFisher).GetField("strengthMultiplier", flags)?.GetValue(__instance) ?? 0.5f);

                    rb.AddForce(forward * Mathf.Lerp(500f, 1000f, strengthMultiplier) + forward * config.ExtraBobberForce);
                    GrapplingRodPlugin.Log($"[Grapple] Server bobber spawned for {__instance.player.name}");

                    try {
                        var sendPlayCastField = typeof(UseableFisher).GetField("SendPlayCast", BindingFlags.Static | BindingFlags.NonPublic);
                        var sendPlayCast = (ClientInstanceMethod)sendPlayCastField?.GetValue(null);
                        sendPlayCast?.Invoke(__instance.GetNetId(), ENetReliability.Unreliable, __instance.channel.GatherRemoteClientConnectionsExcludingOwner());
                    } catch { }
                }
            }

            return false;
        }

        [HarmonyPatch("startPrimary")]
        [HarmonyPrefix]
        public static bool StartPrimaryPrefix(UseableFisher __instance, ref bool __result)
        { 
            if (__instance.player == null) return true;
            
            bool isGrapple = IsGrapplingRod(__instance.player.equipment.asset);
            if (!isGrapple) return true;

            var flags = BindingFlags.Instance | BindingFlags.NonPublic;
            
            // Проверяем, не занят ли игрок уже каким-то действием
            bool isFishing = (bool)(typeof(UseableFisher).GetField("isFishing", flags)?.GetValue(__instance) ?? false);
            bool isReeling = (bool)(typeof(UseableFisher).GetField("isReeling", flags)?.GetValue(__instance) ?? false);
            bool isCasting = (bool)(typeof(UseableFisher).GetField("isCasting", flags)?.GetValue(__instance) ?? false);
            bool isStrengthening = (bool)(typeof(UseableFisher).GetField("isStrengthening", flags)?.GetValue(__instance) ?? false);

            GrapplingRodPlugin.Log($"[Grapple] StartPrimary: Player={__instance.player.name}, Fishing={isFishing}, Reeling={isReeling}, Casting={isCasting}, Strengthening={isStrengthening}");

            if (isReeling || isCasting || isStrengthening)
            {
                GrapplingRodPlugin.Log($"[Grapple] Action blocked: player is busy (Reeling={isReeling}, Casting={isCasting}, Strengthening={isStrengthening})");
                __result = false;
                return false;
            }

            var bobberTransformField = typeof(UseableFisher).GetField("bobberTransform", flags);
            Transform bobber = (Transform)bobberTransformField?.GetValue(__instance);

            if (bobber != null)
            {
                if (Provider.isServer)
                {
                    var grapple = bobber.GetComponent<GrappleBobber>();
                    bool isStuck = grapple != null && grapple.IsStuck;
                    
                    if (isStuck)
                    {
                        var config = GrapplingRodPlugin.Instance?.ConfigurationInstance ?? new GrapplingRodConfiguration();
                        Vector3 direction = (bobber.position - __instance.player.transform.position).normalized;
                        float distance = Vector3.Distance(bobber.position, __instance.player.transform.position);
                        float distanceBonus = Mathf.Clamp(distance / 50f, 1f, 3f); 
                        Vector3 impulse = direction * (config.LaunchSpeed * distanceBonus) + Vector3.up * (config.UpwardImpulse * (distanceBonus * 0.5f));
                        
                        __instance.player.movement.pendingLaunchVelocity += impulse;
                        GrapplingRodPlugin.Log($"[Grapple] Impulse applied to {__instance.player.name}: {impulse}");
                    }
                    else
                    {
                        GrapplingRodPlugin.Log($"[Grapple] Reeling in loose bobber for {__instance.player.name}");
                    }

                    UnityEngine.Object.Destroy(bobber.gameObject);
                    bobberTransformField.SetValue(__instance, null);
                    ResetStates(__instance);
                }
                
                __result = false; // Не вызываем stopPrimary при подсечке
                return false; 
            }

            if (Provider.isServer)
            {
                typeof(UseableFisher).GetField("isStrengthening", flags)?.SetValue(__instance, true);
                typeof(UseableFisher).GetField("strengthMultiplier", flags)?.SetValue(__instance, 0f);
                GrapplingRodPlugin.Log($"[Grapple] Starting cast for {__instance.player.name}");
            }

            __result = true; // Вызываем stopPrimary для заброса
            return false;
        }

        [HarmonyPatch("ReceiveCatch")]
        [HarmonyPrefix]
        public static bool ReceiveCatchPrefix(UseableFisher __instance)
        {
            // Нам не нужно стандартное поведение ReceiveCatch для крюка-кошки
            if (__instance.player != null && IsGrapplingRod(__instance.player.equipment.asset))
            {
                GrapplingRodPlugin.Log($"[Grapple] ReceiveCatch suppressed for {__instance.player.name}");
                return false;
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(PlayerEquipment))]
    public static class PlayerEquipmentPatches
    {
        [HarmonyPatch("equip")]
        [HarmonyPostfix]
        public static void EquipPostfix(PlayerEquipment __instance)
        {
            if (__instance.asset == null) return;
            
            GrapplingRodPlugin.Log($"[Equip] {__instance.player.name} equipped {__instance.asset.itemName} (ID: {__instance.asset.id}, Useable: {__instance.asset.useable})");
            
            if (__instance.useable != null)
            {
                GrapplingRodPlugin.Log($"[Equip] Useable type: {__instance.useable.GetType().Name}");
            }
        }
    }
}
