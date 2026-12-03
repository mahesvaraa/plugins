#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using OpenMod.API.Ioc;
using OpenMod.API.Prioritization;
using OpenMod.Core.Helpers;
using OpenMod.Unturned.Players;
using OpenMod.Unturned.Users;
using PurchaseZones.Models;
using SDG.Unturned;
using UnityEngine;

namespace PurchaseZones.Services
{
    public class PurchaseZoneManager : IDisposable
    {
        private readonly Configuration m_Configuration;
        private readonly IStringLocalizer<PurchaseZonesPlugin> m_StringLocalizer;
        private readonly IUnturnedUserDirectory m_UserDirectory;
        private readonly IServiceProvider m_ServiceProvider;
        private readonly ILogger<PurchaseZoneManager> m_Logger;
        
        private readonly Dictionary<string, string> m_PlayerCurrentZones = new Dictionary<string, string>();
        private bool m_IsDisposed;

        public PurchaseZoneManager(
            Configuration configuration,
            IStringLocalizer<PurchaseZonesPlugin> stringLocalizer,
            IUnturnedUserDirectory userDirectory,
            IServiceProvider serviceProvider,
            ILogger<PurchaseZoneManager> logger)
        {
            m_Configuration = configuration;
            m_StringLocalizer = stringLocalizer;
            m_UserDirectory = userDirectory;
            m_ServiceProvider = serviceProvider;
            m_Logger = logger;

            StartCheckLoop().Forget();
        }

        private async UniTaskVoid StartCheckLoop()
        {
            while (!m_IsDisposed)
            {
                var interval = m_Configuration.CheckIntervalSeconds;
                await UniTask.Delay(TimeSpan.FromSeconds(interval));
                await CheckPlayers();
            }
        }

        private async UniTask CheckPlayers()
        {
            var config = m_Configuration;
            if (config == null)
            {
                m_Logger.LogWarning("Configuration is null!");
                return;
            }

            if (config.Zones == null || config.Zones.Count == 0)
            {
                m_Logger.LogWarning("No zones found in configuration! Check if your config.yaml is formatted correctly.");
                return;
            }

            await UniTask.SwitchToMainThread();

            var users = m_UserDirectory.GetOnlineUsers().ToList();
            // m_Logger.LogDebug($"Checking {users.Count} online users against {config.Zones.Count} zones...");

            foreach (var user in users)
            {
                var player = user.Player;
                if (player == null) continue;

                var position = player.Player.transform.position;
                
                var zone = config.Zones.FirstOrDefault(z => {
                    var zonePos = z.Position.ToVector3();
                    var distance = Vector3.Distance(position, zonePos);
                    m_Logger.LogInformation($"Player {user.DisplayName} distance to {z.Name}: {distance} (Radius: {z.Radius})");
                    return distance <= z.Radius;
                });
                
                string playerId = user.Id;
                m_PlayerCurrentZones.TryGetValue(playerId, out string? lastZoneId);

                if (zone != null && zone.Id != lastZoneId)
                {
                    // Entered new zone
                    m_PlayerCurrentZones[playerId] = zone.Id;
                    
                    var itemAsset = Assets.find(EAssetType.ITEM, zone.ItemId) as ItemAsset;
                    var itemName = itemAsset?.FriendlyName ?? zone.ItemId.ToString();

                    await UniTask.SwitchToThreadPool();
                    await user.PrintMessageAsync(m_StringLocalizer["purchase_zones:enter_zone", zone.Name, itemName, zone.Cost]);
                    await UniTask.SwitchToMainThread();

                    if (zone.EffectId != 0)
                    {
                        EffectManager.sendUIEffect(zone.EffectId, (short)zone.EffectId, user.Player.Player.channel.owner.transportConnection, true, zone.Name, itemName, zone.Cost.ToString());
                    }
                }
                else if (zone == null && lastZoneId != null)
                {
                    // Left zone
                    m_PlayerCurrentZones.Remove(playerId);
                    var lastZone = config.Zones.FirstOrDefault(z => z.Id == lastZoneId);

                    await UniTask.SwitchToThreadPool();
                    await user.PrintMessageAsync(m_StringLocalizer["purchase_zones:exit_zone", lastZone?.Name ?? "Unknown"]);
                    await UniTask.SwitchToMainThread();

                    var lastZoneEffect = config.Zones.FirstOrDefault(z => z.Id == lastZoneId);
                    if (lastZoneEffect != null && lastZoneEffect.EffectId != 0)
                    {
                        EffectManager.askEffectClearByID(lastZoneEffect.EffectId, user.Player.Player.channel.owner.transportConnection);
                    }
                }
            }

            await UniTask.SwitchToThreadPool();
        }

        public PurchaseZone? GetCurrentZone(string playerId)
        {
            if (m_PlayerCurrentZones.TryGetValue(playerId, out string? zoneId))
            {
                return m_Configuration.Zones?.FirstOrDefault(z => z.Id == zoneId);
            }
            return null;
        }

        public async UniTask PurchaseAsync(UnturnedUser user)
        {
            var zone = GetCurrentZone(user.Id);
            if (zone == null)
            {
                await user.PrintMessageAsync(m_StringLocalizer["purchase_zones:not_in_zone"]);
                return;
            }

            var player = user.Player;

            if (zone.UseExperience)
            {
                if (player.Player.skills.experience < zone.Cost)
                {
                    await user.PrintMessageAsync(m_StringLocalizer["purchase_zones:insufficient_funds", "XP", zone.Cost]);
                    return;
                }

                await UniTask.SwitchToMainThread();
                player.Player.skills.askSpend(zone.Cost);
            }
            else
            {
                await UniTask.SwitchToMainThread();
            }

            player.Player.inventory.tryAddItem(new Item(zone.ItemId, EItemOrigin.ADMIN), true);

            var itemAsset = Assets.find(EAssetType.ITEM, zone.ItemId) as ItemAsset;
            var itemName = itemAsset?.FriendlyName ?? zone.ItemId.ToString();

            await UniTask.SwitchToThreadPool();
            await user.PrintMessageAsync(m_StringLocalizer["purchase_zones:success", itemName, zone.Cost, zone.UseExperience ? "XP" : "money"]);
        }

        public void Dispose()
        {
            m_IsDisposed = true;
        }
    }
}
