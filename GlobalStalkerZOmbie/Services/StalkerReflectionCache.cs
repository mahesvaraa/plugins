using System;
using System.Collections.Generic;
using System.Reflection;
using Microsoft.Extensions.Logging;
using ILogger = Microsoft.Extensions.Logging.ILogger;
using SDG.NetTransport;
using SDG.Unturned;
using UnityEngine;

namespace GlobalStalkerZombie.Services
{
    public static class StalkerReflectionCache
    {
        private static FieldInfo? s_ZombieSeekerField;
        private static FieldInfo? s_ZombiePlayerField;
        private static FieldInfo? s_ZombieTargetField;
        private static FieldInfo? s_ZombieIsTickingField;
        private static FieldInfo? s_ZombieHealthField;
        private static FieldInfo? s_ZombieMaxHealthField;
        private static MethodInfo? s_ZombieSetTickingMethod;
        private static FieldInfo? s_PlayerNavField;
        private static FieldInfo? s_ZombieManagerInstanceField;
        private static FieldInfo? s_RegionsWithPlayersField;
        private static MethodInfo? s_SendZombiesToPlayerMethod;

        public static bool IsInitialized { get; private set; }

        public static void Initialize(ILogger? logger = null)
        {
            try
            {
                const BindingFlags instanceFlags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
                const BindingFlags staticFlags = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;

                // Zombie reflection
                s_ZombieSeekerField = typeof(Zombie).GetField("seeker", instanceFlags);
                s_ZombiePlayerField = typeof(Zombie).GetField("player", instanceFlags);
                s_ZombieTargetField = typeof(Zombie).GetField("target", instanceFlags);
                s_ZombieIsTickingField = typeof(Zombie).GetField("isTicking", instanceFlags);
                s_ZombieHealthField = typeof(Zombie).GetField("health", instanceFlags);
                s_ZombieMaxHealthField = typeof(Zombie).GetField("maxHealth", instanceFlags);
                s_ZombieSetTickingMethod = typeof(Zombie).GetMethod("setTicking", instanceFlags, null, new[] { typeof(bool) }, null);

                // PlayerMovement reflection
                s_PlayerNavField = typeof(PlayerMovement).GetField("_nav", instanceFlags);

                // ZombieManager reflection
                s_ZombieManagerInstanceField = typeof(ZombieManager).GetField("manager", staticFlags);
                s_RegionsWithPlayersField = typeof(ZombieManager).GetField("regionsWithPlayers", staticFlags);
                s_SendZombiesToPlayerMethod = typeof(ZombieManager).GetMethod(
                    "SendZombiesToPlayer",
                    instanceFlags,
                    null,
                    new[] { typeof(ITransportConnection), typeof(byte) },
                    null);

                // Validation
                bool allValid = true;
                if (s_ZombieSeekerField == null) { logger?.LogError("Failed to reflect Zombie.seeker"); allValid = false; }
                if (s_ZombiePlayerField == null) { logger?.LogError("Failed to reflect Zombie.player"); allValid = false; }
                if (s_ZombieTargetField == null) { logger?.LogError("Failed to reflect Zombie.target"); allValid = false; }
                if (s_ZombieSetTickingMethod == null) { logger?.LogError("Failed to reflect Zombie.setTicking(bool)"); allValid = false; }
                if (s_PlayerNavField == null) { logger?.LogError("Failed to reflect PlayerMovement._nav"); allValid = false; }
                if (s_RegionsWithPlayersField == null) { logger?.LogError("Failed to reflect ZombieManager.regionsWithPlayers"); allValid = false; }
                if (s_SendZombiesToPlayerMethod == null) { logger?.LogError("Failed to reflect ZombieManager.SendZombiesToPlayer"); allValid = false; }

                IsInitialized = allValid;
                if (allValid)
                {
                    logger?.LogInformation("StalkerReflectionCache initialized successfully.");
                }
                else
                {
                    logger?.LogWarning("StalkerReflectionCache initialized with some missing members.");
                }
            }
            catch (Exception ex)
            {
                logger?.LogError(ex, "Exception while initializing StalkerReflectionCache.");
            }
        }

        public static IUnturnedPathfindingMovementComponentInterface? GetZombieSeeker(Zombie zombie)
        {
            return s_ZombieSeekerField?.GetValue(zombie) as IUnturnedPathfindingMovementComponentInterface;
        }

        public static void SetZombieSeeker(Zombie zombie, IUnturnedPathfindingMovementComponentInterface seeker)
        {
            s_ZombieSeekerField?.SetValue(zombie, seeker);
        }

        public static Player? GetZombiePlayer(Zombie zombie)
        {
            return s_ZombiePlayerField?.GetValue(zombie) as Player;
        }

        public static void SetZombiePlayer(Zombie zombie, Player? player)
        {
            s_ZombiePlayerField?.SetValue(zombie, player);
        }

        public static Transform? GetZombieTarget(Zombie zombie)
        {
            return s_ZombieTargetField?.GetValue(zombie) as Transform;
        }

        public static void SetZombieTarget(Zombie zombie, Transform? target)
        {
            s_ZombieTargetField?.SetValue(zombie, target);
        }

        public static bool GetZombieIsTicking(Zombie zombie)
        {
            if (s_ZombieIsTickingField != null)
            {
                return (bool)s_ZombieIsTickingField.GetValue(zombie);
            }
            return false;
        }

        public static void SetZombieTicking(Zombie zombie, bool wantsToTick)
        {
            s_ZombieSetTickingMethod?.Invoke(zombie, new object[] { wantsToTick });
        }

        public static ushort GetZombieHealth(Zombie zombie)
        {
            return (ushort)(s_ZombieHealthField?.GetValue(zombie) ?? (ushort)0);
        }

        public static ushort GetZombieMaxHealth(Zombie zombie)
        {
            return (ushort)(s_ZombieMaxHealthField?.GetValue(zombie) ?? (ushort)0);
        }

        public static void SetZombieHealth(Zombie zombie, ushort newHealth)
        {
            s_ZombieHealthField?.SetValue(zombie, newHealth);
            s_ZombieMaxHealthField?.SetValue(zombie, newHealth);
        }

        public static byte GetPlayerNav(PlayerMovement movement)
        {
            if (s_PlayerNavField != null)
            {
                return (byte)s_PlayerNavField.GetValue(movement);
            }
            return movement.nav;
        }

        public static void SetPlayerNav(PlayerMovement movement, byte nav)
        {
            s_PlayerNavField?.SetValue(movement, nav);
        }

        public static HashSet<int>? RegionsWithPlayers
        {
            get => s_RegionsWithPlayersField?.GetValue(null) as HashSet<int>;
        }

        public static bool SendZombiesToPlayer(ITransportConnection transportConnection, byte bound)
        {
            if (s_SendZombiesToPlayerMethod == null) return false;
            var manager = ZombieManager.instance;
            if (manager == null) return false;

            try
            {
                s_SendZombiesToPlayerMethod.Invoke(manager, new object[] { transportConnection, bound });
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }
    }
}
