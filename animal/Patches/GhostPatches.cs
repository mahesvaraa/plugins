using System.Collections.Generic;
using HarmonyLib;
using SDG.Unturned;
using UnityEngine;

namespace AnimalControl.Patches
{
    [HarmonyPatch(typeof(PlayerManager), "IsPlayerCulledAtPosition")]
    public static class GhostCullingPatch
    {
        public static void Postfix(SteamPlayer testPlayer, SteamPlayer viewer, ref bool __result)
        {
            if (__result) return;
            if (testPlayer == null || viewer == null || testPlayer == viewer) return;

            if (AnimalControlPlugin.Instance != null && AnimalControlPlugin.Instance.IsControlling(testPlayer.playerID.steamID))
            {
                __result = true; // Culled (invisible) for all other players
            }
        }
    }

    [HarmonyPatch(typeof(Zombie), "alert", new System.Type[] { typeof(Player) })]
    public static class GhostZombieAlertPatch
    {
        public static bool Prefix(Player newPlayer)
        {
            if (newPlayer == null) return true;
            if (AnimalControlPlugin.Instance != null && AnimalControlPlugin.Instance.IsControlling(newPlayer.channel.owner.playerID.steamID))
            {
                return false; // Zombies do not target phantom player
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(AnimalManager), "getAnimalsInRadius")]
    public static class AnimalManagerRadiusPatch
    {
        public static bool Prefix(Vector3 center, float sqrRadius, List<Animal> result)
        {
            if (AnimalManager.animals == null) return false;

            for (int i = 0; i < AnimalManager.animals.Count; i++)
            {
                Animal animal = AnimalManager.animals[i];
                if (animal != null && animal.gameObject != null && !animal.isDead && (animal.transform.position - center).sqrMagnitude < sqrRadius)
                {
                    result.Add(animal);
                }
            }

            return false;
        }
    }
}
