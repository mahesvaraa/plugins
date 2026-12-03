using GlobalStalkerZombie.Components;
using GlobalStalkerZombie.Services;
using HarmonyLib;
using SDG.NetTransport;
using SDG.Unturned;
using UnityEngine;

namespace GlobalStalkerZombie.Patches
{
    /// <summary>
    /// Patch 1: Spoof target player's nav during Zombie.tick() if nav == 255
    /// so vanilla tick doesn't abort pursuit with leave(true).
    /// </summary>
    [HarmonyPatch(typeof(Zombie), nameof(Zombie.tick))]
    public static class ZombieTickPatch
    {
        public struct NavSpoofState
        {
            public PlayerMovement? Movement;
            public byte OriginalNav;
            public bool Spoofed;
        }

        [HarmonyPrefix]
        public static void Prefix(Zombie __instance, out NavSpoofState __state)
        {
            __state = default;
            if (__instance == null) return;

            var stalker = __instance.GetComponent<StalkerZombieComponent>();
            if (stalker == null || !stalker.IsActive) return;

            var targetPlayer = StalkerReflectionCache.GetZombiePlayer(__instance);
            if (targetPlayer?.movement == null) return;

            byte realNav = targetPlayer.movement.nav;
            if (realNav == 255)
            {
                // Temporarily spoof _nav to zombie's bound during tick execution
                StalkerReflectionCache.SetPlayerNav(targetPlayer.movement, __instance.bound);
                __state = new NavSpoofState
                {
                    Movement = targetPlayer.movement,
                    OriginalNav = realNav,
                    Spoofed = true
                };
            }
        }

        [HarmonyPostfix]
        public static void Postfix(NavSpoofState __state)
        {
            if (__state.Spoofed && __state.Movement != null)
            {
                // Restore real nav = 255
                StalkerReflectionCache.SetPlayerNav(__state.Movement, __state.OriginalNav);
            }
        }
    }

    /// <summary>
    /// Patch 2a: Send remote packets (SendZombieStates, SendZombieAlive, SendZombieAttack, etc.)
    /// to all clients that have the stalker region loaded, regardless of their current bound.
    /// </summary>
    [HarmonyPatch(typeof(ZombieManager), nameof(ZombieManager.GatherRemoteClientConnections), new[] { typeof(byte) })]
    public static class GatherRemoteClientsPatch
    {
        [HarmonyPostfix]
        public static void Postfix(byte bound, ref PooledTransportConnectionList __result)
        {
            if (!StalkerZombieManager.IsStalkerBound(bound))
                return;

            foreach (var client in Provider.clients)
            {
                if (client?.player == null || client.transportConnection == null) continue;
                if (!StalkerZombieManager.HasClientLoadedBound(client.playerID.steamID, bound)) continue;

                if (!__result.Contains(client.transportConnection))
                {
                    __result.Add(client.transportConnection);
                }
            }
        }
    }

    /// <summary>
    /// Patch 2b: Send local/loopback client packets (e.g. sendZombieSpark)
    /// to all clients that have the stalker region loaded.
    /// </summary>
    [HarmonyPatch(typeof(ZombieManager), nameof(ZombieManager.GatherClientConnections), new[] { typeof(byte) })]
    public static class GatherClientsPatch
    {
        [HarmonyPostfix]
        public static void Postfix(byte bound, ref PooledTransportConnectionList __result)
        {
            if (!StalkerZombieManager.IsStalkerBound(bound))
                return;

            foreach (var client in Provider.clients)
            {
                if (client?.player == null || client.transportConnection == null) continue;
                if (!StalkerZombieManager.HasClientLoadedBound(client.playerID.steamID, bound)) continue;

                if (!__result.Contains(client.transportConnection))
                {
                    __result.Add(client.transportConnection);
                }
            }
        }
    }

    /// <summary>
    /// Patch 3: Keep stalker's region in ZombieManager.regionsWithPlayers so Zombie.OnUpdate()
    /// continues running every frame even when no players are inside that city's bounding box.
    /// </summary>
    [HarmonyPatch(typeof(ZombieRegion), nameof(ZombieRegion.PlayerCountInRegion), MethodType.Setter)]
    public static class KeepRegionAwakePatch
    {
        [HarmonyPostfix]
        public static void Postfix(ZombieRegion __instance)
        {
            if (__instance != null && StalkerZombieManager.IsStalkerBound(__instance.nav))
            {
                StalkerReflectionCache.RegionsWithPlayers?.Add(__instance.nav);
            }
        }
    }

    /// <summary>
    /// Patch 4: Prevent vanilla UndergroundAllowlist check in Zombie.tick() from teleporting
    /// the stalker zombie back to its origin city spawnpoint.
    /// </summary>
    [HarmonyPatch(typeof(ZombieManager), nameof(ZombieManager.teleportZombieBackIntoMap), new[] { typeof(Zombie) })]
    public static class PreventStalkerTeleportPatch
    {
        [HarmonyPrefix]
        public static bool Prefix(Zombie zombie)
        {
            if (zombie == null) return true;

            var stalker = zombie.GetComponent<StalkerZombieComponent>();
            if (stalker != null && stalker.IsActive)
            {
                // Prevent teleports to city; if below ground, raise back up to terrain
                float groundY = LevelGround.getHeight(zombie.transform.position);
                if (zombie.transform.position.y < groundY - 0.5f)
                {
                    var cc = zombie.GetComponent<CharacterController>();
                    if (cc != null) cc.enabled = false;
                    Vector3 pos = zombie.transform.position;
                    pos.y = groundY + 0.2f;
                    zombie.transform.position = pos;
                    if (cc != null) cc.enabled = true;
                }
                return false;
            }

            return true;
        }
    }
}
