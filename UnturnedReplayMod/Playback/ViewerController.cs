using System;
using System.Collections.Generic;
using SDG.Unturned;
using Steamworks;
using UnityEngine;

namespace UnturnedReplay.Playback
{
    /// <summary>
    /// Manages viewer state during replays: preserves position, provides invulnerability, and handles returns.
    /// </summary>
    public static class ViewerController
    {
        private static readonly HashSet<CSteamID> s_ActiveViewers = new();
        private static bool s_Subscribed;

        public static void Initialize()
        {
            if (s_Subscribed) return;
            DamageTool.damagePlayerRequested += HandleDamagePlayerRequested;
            s_Subscribed = true;
        }

        public static void Shutdown()
        {
            if (!s_Subscribed) return;
            DamageTool.damagePlayerRequested -= HandleDamagePlayerRequested;
            s_ActiveViewers.Clear();
            s_Subscribed = false;
        }

        public static bool IsViewerActive(CSteamID steamId)
        {
            return s_ActiveViewers.Contains(steamId);
        }

        /// <summary>
        /// Saves viewer original position, grants invulnerability, and teleports them to a vantage point.
        /// </summary>
        public static void PrepareViewer(Player player, Vector3 focusPoint, out Vector3 originalPos, out float originalYaw)
        {
            Initialize();

            originalPos = player.transform.position;
            originalYaw = player.transform.rotation.eulerAngles.y;

            var steamId = player.channel.owner.playerID.steamID;
            s_ActiveViewers.Add(steamId);

            // Teleport viewer slightly above scene so client loads map chunk & actors aren't culled by distance
            Vector3 vantagePoint = focusPoint + Vector3.up * 5f;
            player.teleportToLocationUnsafe(vantagePoint, originalYaw);
        }

        /// <summary>
        /// Restores viewer position and removes invulnerability.
        /// </summary>
        public static void RestoreViewer(Player player, Vector3 originalPos, float originalYaw)
        {
            if (player == null) return;

            var steamId = player.channel.owner.playerID.steamID;
            s_ActiveViewers.Remove(steamId);

            player.teleportToLocationUnsafe(originalPos, originalYaw);
        }

        public static void RemoveViewer(CSteamID steamId)
        {
            s_ActiveViewers.Remove(steamId);
        }

        private static void HandleDamagePlayerRequested(ref DamagePlayerParameters parameters, ref bool shouldAllow)
        {
            if (!shouldAllow) return;

            if (parameters.player != null && parameters.player.channel != null && parameters.player.channel.owner != null)
            {
                if (s_ActiveViewers.Contains(parameters.player.channel.owner.playerID.steamID))
                {
                    shouldAllow = false;
                    return;
                }
            }

            if (parameters.killer != CSteamID.Nil && s_ActiveViewers.Contains(parameters.killer))
            {
                shouldAllow = false;
            }
        }
    }
}
