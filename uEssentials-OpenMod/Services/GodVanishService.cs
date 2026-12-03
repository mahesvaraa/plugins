#nullable enable
using UEssentialsOpenMod.Extensions;
using System;
using System.Collections.Generic;
using Microsoft.Extensions.DependencyInjection;
using OpenMod.API.Ioc;
using OpenMod.API.Eventing;
using OpenMod.Core.Eventing;
using OpenMod.Unturned.Players.Life.Events;
using OpenMod.Unturned.Users.Events;
using System.Threading.Tasks;
using UEssentialsOpenMod;
using SDG.Unturned;
using UnityEngine;
using Steamworks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Localization;
using OpenMod.Unturned.Users;
using OpenMod.Unturned.Players;
using OpenMod.Core.Users;
using OpenMod.Core.Ioc;

namespace UEssentialsOpenMod.Services
{
    [PluginServiceImplementation(Lifetime = ServiceLifetime.Singleton)]
    public class GodVanishService : IGodVanishService, 
        IEventListener<UnturnedPlayerDamagingEvent>, 
        IEventListener<UnturnedPlayerFallDamagingEvent>,
        IEventListener<UnturnedPlayerRevivedEvent>,
        IEventListener<UnturnedPlayerSpawnedEvent>,
        IEventListener<UnturnedPlayerDyingEvent>,
        IEventListener<UnturnedUserDisconnectedEvent>,
        IDisposable
    {
        private readonly HashSet<string> m_GodModePlayers = new HashSet<string>();
        private readonly HashSet<string> m_VanishModePlayers = new HashSet<string>();
        private readonly HashSet<string> m_InfiniteStaminaPlayers = new HashSet<string>();
        private readonly HashSet<string> m_KeepInventoryPlayers = new HashSet<string>();
        private readonly HashSet<string> m_MaxSkillsPersistentPlayers = new HashSet<string>();
        private readonly HashSet<string> m_MaxSkillsOverpoweredPlayers = new HashSet<string>();
        private readonly Dictionary<string, DateTime> m_SpawnProtectedPlayers = new Dictionary<string, DateTime>();
        private readonly object m_Lock = new object();
        private readonly IConfiguration m_Configuration;
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;

        public GodVanishService(IConfiguration configuration, IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer)
        {
            m_Configuration = configuration;
            m_StringLocalizer = stringLocalizer;
            DamageTool.playerDamaged += OnPlayerDamaged;
        }

        public void Dispose()
        {
            DamageTool.playerDamaged -= OnPlayerDamaged;
        }

        private void OnPlayerDamaged(Player player, ref EDeathCause cause, ref ELimb limb, ref CSteamID killer, ref Vector3 direction, ref float damage, ref float times, ref bool canDamage)
        {
            string steamId = player.channel.owner.playerID.steamID.m_SteamID.ToString();
            if (IsGodModeEnabled(steamId) || IsSpawnProtected(steamId))
            {
                canDamage = false;
                damage = 0;
                
                // Block explosion damage that might not set canDamage = false correctly
                if (cause == EDeathCause.GRENADE || cause == EDeathCause.CHARGE || cause == EDeathCause.LANDMINE || 
                    cause == EDeathCause.MISSILE || cause == EDeathCause.SPLASH || cause == EDeathCause.VEHICLE)
                {
                    damage = 0;
                    times = 0;
                }
            }
        }

        public bool IsGodModeEnabled(string steamId)
        {
            lock (m_Lock)
            {
                return m_GodModePlayers.Contains(steamId);
            }
        }

        public void SetGodMode(string steamId, bool enabled)
        {
            lock (m_Lock)
            {
                if (enabled) m_GodModePlayers.Add(steamId);
                else m_GodModePlayers.Remove(steamId);
            }
        }

        public bool ToggleGodMode(string steamId)
        {
            lock (m_Lock)
            {
                bool newState = !m_GodModePlayers.Contains(steamId);
                if (newState) m_GodModePlayers.Add(steamId);
                else m_GodModePlayers.Remove(steamId);
                return newState;
            }
        }

        public bool IsInfiniteStaminaEnabled(string steamId)
        {
            lock (m_Lock)
            {
                return m_InfiniteStaminaPlayers.Contains(steamId);
            }
        }

        public void SetInfiniteStamina(string steamId, bool enabled)
        {
            lock (m_Lock)
            {
                if (enabled) m_InfiniteStaminaPlayers.Add(steamId);
                else m_InfiniteStaminaPlayers.Remove(steamId);
            }
        }

        public bool ToggleInfiniteStamina(string steamId)
        {
            lock (m_Lock)
            {
                bool newState = !m_InfiniteStaminaPlayers.Contains(steamId);
                if (newState) m_InfiniteStaminaPlayers.Add(steamId);
                else m_InfiniteStaminaPlayers.Remove(steamId);
                return newState;
            }
        }

        public bool IsKeepInventoryEnabled(string steamId)
        {
            lock (m_Lock)
            {
                return m_KeepInventoryPlayers.Contains(steamId);
            }
        }

        public void SetKeepInventory(string steamId, bool enabled)
        {
            lock (m_Lock)
            {
                if (enabled) m_KeepInventoryPlayers.Add(steamId);
                else m_KeepInventoryPlayers.Remove(steamId);
            }
        }

        public bool ToggleKeepInventory(string steamId)
        {
            lock (m_Lock)
            {
                bool newState = !m_KeepInventoryPlayers.Contains(steamId);
                if (newState) m_KeepInventoryPlayers.Add(steamId);
                else m_KeepInventoryPlayers.Remove(steamId);
                return newState;
            }
        }

        public bool IsSpawnProtected(string steamId)
        {
            lock (m_Lock)
            {
                if (m_SpawnProtectedPlayers.TryGetValue(steamId, out DateTime expiry))
                {
                    if (DateTime.UtcNow < expiry)
                    {
                        return true;
                    }
                    m_SpawnProtectedPlayers.Remove(steamId);
                }
                return false;
            }
        }

        public void SetSpawnProtection(string steamId, int durationSeconds)
        {
            lock (m_Lock)
            {
                m_SpawnProtectedPlayers[steamId] = DateTime.UtcNow.AddSeconds(durationSeconds);
            }
        }

        public bool IsVanishModeEnabled(string steamId)
        {
            lock (m_Lock)
            {
                return m_VanishModePlayers.Contains(steamId);
            }
        }

        public void SetVanishMode(string steamId, bool enabled)
        {
            lock (m_Lock)
            {
                if (enabled) m_VanishModePlayers.Add(steamId);
                else m_VanishModePlayers.Remove(steamId);
            }
        }

        public bool ToggleVanishMode(string steamId)
        {
            lock (m_Lock)
            {
                bool newState = !m_VanishModePlayers.Contains(steamId);
                if (newState) m_VanishModePlayers.Add(steamId);
                else m_VanishModePlayers.Remove(steamId);
                return newState;
            }
        }

        public bool IsMaxSkillsPersistent(string steamId)
        {
            lock (m_Lock)
            {
                return m_MaxSkillsPersistentPlayers.Contains(steamId) || m_MaxSkillsOverpoweredPlayers.Contains(steamId);
            }
        }

        public void SetMaxSkillsPersistent(string steamId, bool enabled)
        {
            lock (m_Lock)
            {
                if (enabled) m_MaxSkillsPersistentPlayers.Add(steamId);
                else m_MaxSkillsPersistentPlayers.Remove(steamId);
            }
        }

        public bool ToggleMaxSkillsPersistent(string steamId)
        {
            lock (m_Lock)
            {
                bool newState = !m_MaxSkillsPersistentPlayers.Contains(steamId);
                if (newState) m_MaxSkillsPersistentPlayers.Add(steamId);
                else m_MaxSkillsPersistentPlayers.Remove(steamId);
                return newState;
            }
        }

        public bool IsMaxSkillsOverpowered(string steamId)
        {
            lock (m_Lock)
            {
                return m_MaxSkillsOverpoweredPlayers.Contains(steamId);
            }
        }

        public void SetMaxSkillsOverpowered(string steamId, bool enabled)
        {
            lock (m_Lock)
            {
                if (enabled) m_MaxSkillsOverpoweredPlayers.Add(steamId);
                else m_MaxSkillsOverpoweredPlayers.Remove(steamId);
            }
        }

        public bool ToggleMaxSkillsOverpowered(string steamId)
        {
            lock (m_Lock)
            {
                bool newState = !m_MaxSkillsOverpoweredPlayers.Contains(steamId);
                if (newState) m_MaxSkillsOverpoweredPlayers.Add(steamId);
                else m_MaxSkillsOverpoweredPlayers.Remove(steamId);
                return newState;
            }
        }

        [EventListener(Priority = EventListenerPriority.Highest)]
        public Task HandleEventAsync(object? sender, UnturnedPlayerDamagingEvent @event)
        {
            string steamId = @event.Player.SteamId.m_SteamID.ToString();
            if (IsGodModeEnabled(steamId) || IsSpawnProtected(steamId))
            {
                @event.IsCancelled = true;
                @event.DamageAmount = 0;
            }
            return Task.CompletedTask;
        }

        [EventListener(Priority = EventListenerPriority.Highest)]
        public Task HandleEventAsync(object? sender, UnturnedPlayerFallDamagingEvent @event)
        {
            string steamId = @event.Player.SteamId.m_SteamID.ToString();
            if (IsGodModeEnabled(steamId) || IsSpawnProtected(steamId))
            {
                @event.IsCancelled = true;
                @event.DamageAmount = 0;
            }
            return Task.CompletedTask;
        }

        [EventListener(Priority = EventListenerPriority.Highest)]
        public Task HandleEventAsync(object? sender, UnturnedPlayerDyingEvent @event)
        {
            if (IsGodModeEnabled(@event.Player.SteamId.m_SteamID.ToString()))
            {
                @event.IsCancelled = true;
            }
            return Task.CompletedTask;
        }

        [EventListener(Priority = EventListenerPriority.Highest)]
        public async Task HandleEventAsync(object? sender, UnturnedPlayerRevivedEvent @event)
        {
            string steamId = @event.Player.SteamId.m_SteamID.ToString();
            
            bool spawnProtectionEnabled = m_Configuration.GetValue<bool>("SpawnProtection:Enabled", true);
            if (spawnProtectionEnabled)
            {
                int duration = m_Configuration.GetValue<int>("SpawnProtection:Duration", 5);
                SetSpawnProtection(steamId, duration);
                await @event.Player.PrintHintAsync(m_StringLocalizer["SPAWN_PROTECTION_STARTED", duration]);
                
                // Optional: wait and notify when ended? Maybe too much spam.
            }

            if (IsMaxSkillsPersistent(steamId))
            {
                var player = @event.Player.Player;
                bool overpower = IsMaxSkillsOverpowered(steamId);
                
                if (overpower)
                {
                    foreach (var skills in player.skills.skills)
                    {
                        foreach (var skill in skills)
                        {
                            skill.maxUnlockableLevel = byte.MaxValue;
                            skill.max = byte.MaxValue;
                        }
                    }
                }
                
                player.skills.ServerUnlockAllSkills();
            }

            // Enable Admin Vision if configured
            var unturnedPlayer = @event.Player.Player;
            if (unturnedPlayer.channel.owner.isAdmin)
            {
                var adminVision = m_Configuration.GetValue<bool>("Admin:Vision", true);
                if (adminVision)
                {
                    unturnedPlayer.look.sendSpecStatsAllowed(true);
                }
            }
        }

        [EventListener(Priority = EventListenerPriority.Highest)]
        public async Task HandleEventAsync(object? sender, UnturnedPlayerSpawnedEvent @event)
        {
            string steamId = @event.Player.SteamId.m_SteamID.ToString();

            bool spawnProtectionEnabled = m_Configuration.GetValue<bool>("SpawnProtection:Enabled", true);
            if (spawnProtectionEnabled)
            {
                int duration = m_Configuration.GetValue<int>("SpawnProtection:Duration", 5);
                SetSpawnProtection(steamId, duration);
                await @event.Player.PrintHintAsync(m_StringLocalizer["SPAWN_PROTECTION_STARTED", duration]);
            }

            if (IsMaxSkillsPersistent(steamId))
            {
                var player = @event.Player.Player;
                bool overpower = IsMaxSkillsOverpowered(steamId);
                
                if (overpower)
                {
                    foreach (var skills in player.skills.skills)
                    {
                        foreach (var skill in skills)
                        {
                            skill.maxUnlockableLevel = byte.MaxValue;
                            skill.max = byte.MaxValue;
                        }
                    }
                }
                
                player.skills.ServerUnlockAllSkills();
            }

            // Enable Admin Vision if configured
            var unturnedPlayer = @event.Player.Player;
            if (unturnedPlayer.channel.owner.isAdmin)
            {
                var adminVision = m_Configuration.GetValue<bool>("Admin:Vision", true);
                if (adminVision)
                {
                    unturnedPlayer.look.sendSpecStatsAllowed(true);
                }
            }
        }

        public Task HandleEventAsync(object? sender, UnturnedUserDisconnectedEvent @event)
        {
            string steamId = @event.User.SteamId.m_SteamID.ToString();
            lock (m_Lock)
            {
                m_GodModePlayers.Remove(steamId);
                m_VanishModePlayers.Remove(steamId);
                m_MaxSkillsPersistentPlayers.Remove(steamId);
                m_MaxSkillsOverpoweredPlayers.Remove(steamId);
                m_SpawnProtectedPlayers.Remove(steamId);
            }
            return Task.CompletedTask;
        }
    }
}
