using System;
using System.Threading.Tasks;
using SDG.Unturned;
using UnityEngine;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using OpenMod.API.Eventing;
using OpenMod.Unturned.Players;
using OpenMod.API.Plugins;
using OpenMod.API.Ioc;
using Microsoft.Extensions.DependencyInjection;
using OpenMod.Unturned.Building.Events;
using Cysharp.Threading.Tasks;

namespace RandomVaults
{
    public class VaultEventListener : IEventListener<UnturnedBarricadeDamagingEvent>
    {
        private readonly IVaultManager m_VaultManager;
        private readonly ILogger<VaultEventListener> m_Logger;
        private readonly IConfiguration m_Configuration;

        public VaultEventListener(
            IVaultManager vaultManager,
            ILogger<VaultEventListener> logger,
            IConfiguration configuration)
        {
            m_VaultManager = vaultManager;
            m_Logger = logger;
            m_Configuration = configuration;
        }

        public Task HandleEventAsync(object sender, UnturnedBarricadeDamagingEvent @event)
        {
            var drop = @event.Buildable.BarricadeDrop;
            if (m_VaultManager.IsVault(drop.instanceID))
            {
                var config = m_Configuration.Get<RandomVaultsConfiguration>();
                if (config == null) return Task.CompletedTask;

                // Check if it will be destroyed
                var data = drop.GetServersideData();
                if (data.barricade.health <= @event.DamageAmount)
                {
                    m_Logger.LogInformation($"Vault with InstanceID {drop.instanceID} was destroyed by {@event.Instigator}.");
                    
                    if (config.Messages.AnnounceDestruction)
                    {
                        ChatManager.serverSendMessage($"Сейф в районе {drop.model.position} был уничтожен!", Palette.COLOR_R, null, null, EChatMode.SAY, null, true);
                    }
                }
            }

            return Task.CompletedTask;
        }
    }
}
