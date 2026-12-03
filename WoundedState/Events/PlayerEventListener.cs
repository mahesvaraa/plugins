using System.Threading.Tasks;
using OpenMod.API.Eventing;
using OpenMod.Unturned.Players.Life.Events;
using OpenMod.Unturned.Players.Useables.Events;
using SDG.Unturned;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Configuration;
using OpenMod.Unturned.Players;
using UnityEngine;

using OpenMod.Unturned.Players.Movement.Events;
using OpenMod.Unturned.Players.Equipment.Events;
using OpenMod.Core.Helpers;
using Cysharp.Threading.Tasks;

namespace WoundedState.Events
{
    public class PlayerEventListener : 
        IEventListener<UnturnedPlayerDamagingEvent>,
        IEventListener<UnturnedPlayerPerformingAidEvent>,
        IEventListener<UnturnedPlayerStanceUpdatedEvent>,
        IEventListener<UnturnedPlayerItemEquippingEvent>,
        IEventListener<UnturnedPlayerRevivedEvent>,
        IEventListener<UnturnedPlayerDeathEvent>
    {
        private readonly WoundedStatePlugin _plugin;
        private readonly IStringLocalizer<WoundedStatePlugin> _localizer;
        private readonly WoundedStateConfiguration _configuration;

        public PlayerEventListener(
            WoundedStatePlugin plugin,
            IStringLocalizer<WoundedStatePlugin> localizer,
            IConfiguration configuration)
        {
            _plugin = plugin;
            _localizer = localizer;
            _configuration = configuration.Get<WoundedStateConfiguration>();
        }

        public Task HandleEventAsync(object? sender, UnturnedPlayerDamagingEvent @event)
        {
            var victim = @event.Player;
            
            // Skip if already dead
            if (victim.Player.life.isDead) return Task.CompletedTask;

            var woundedComp = victim.Player.gameObject.GetComponent<WoundedPlayerComponent>();

            // Case 1: Player is already wounded
            if (woundedComp != null)
            {
                // If taking damage, apply multiplier
                if (@event.DamageAmount > 0)
                {
                    @event.DamageAmount = (byte)Mathf.Min(255, @event.DamageAmount * _configuration.DamageMultiplierWhileDowned);
                }
                return Task.CompletedTask;
            }

            // Case 2: Player is NOT wounded, but taking fatal damage
            if (@event.DamageAmount >= victim.Player.life.health)
            {
                // Put in wounded state instead of dying
                @event.IsCancelled = true;
                
                AsyncHelper.Schedule("Enter Wounded State", async () => {
                    await UniTask.SwitchToMainThread();
                    if (victim.Player == null || victim.Player.life.isDead) return;
                    
                    if (victim.Player.gameObject.GetComponent<WoundedPlayerComponent>() == null)
                    {
                        // Eject from vehicle if any
                        if (victim.Player.movement.getVehicle() != null)
                        {
                            VehicleManager.forceRemovePlayer(victim.Player.channel.owner.playerID.steamID);
                        }

                        victim.Player.gameObject.AddComponent<WoundedPlayerComponent>().Initialize(victim, _configuration, _localizer);
                    }
                });
            }

            return Task.CompletedTask;
        }

        public Task HandleEventAsync(object? sender, UnturnedPlayerPerformingAidEvent @event)
        {
            var target = @event.Target;
            var woundedComp = target.Player.gameObject.GetComponent<WoundedPlayerComponent>();

            if (woundedComp != null)
            {
                // Check if the item is allowed
                if (_configuration.MedicalItemIds.Contains(@event.ConsumeableAsset.id))
                {
                    var instigator = @event.Player;

                    // Start rescue
                    AsyncHelper.Schedule("Finish Rescue", async () => {
                        await UniTask.SwitchToMainThread();
                        
                        // Send messages
                        await instigator.PrintMessageAsync(_localizer["RESCUING", target.Player.channel.owner.playerID.characterName]);
                        await target.PrintMessageAsync(_localizer["RESCUE_STARTED", instigator.Player.channel.owner.playerID.characterName]);

                        woundedComp.FinishRescue();
                    });
                    return Task.CompletedTask;
                }
            }

            return Task.CompletedTask;
        }

        public Task HandleEventAsync(object? sender, UnturnedPlayerStanceUpdatedEvent @event)
        {
            var player = @event.Player;
            var woundedComp = player.Player.gameObject.GetComponent<WoundedPlayerComponent>();

            if (woundedComp != null && player.Player.stance.stance != EPlayerStance.PRONE)
            {
                AsyncHelper.Schedule("Force Prone", async () => {
                    await UniTask.SwitchToMainThread();
                    if (player.Player != null)
                    {
                        player.Player.stance.checkStance(EPlayerStance.PRONE, true);
                    }
                });
            }

            return Task.CompletedTask;
        }

        public Task HandleEventAsync(object? sender, UnturnedPlayerItemEquippingEvent @event)
        {
            var player = @event.Player;
            var woundedComp = player.Player.gameObject.GetComponent<WoundedPlayerComponent>();

            if (woundedComp != null)
            {
                @event.IsCancelled = true;
            }

            return Task.CompletedTask;
        }

        public Task HandleEventAsync(object? sender, UnturnedPlayerRevivedEvent @event)
        {
            var player = @event.Player;
            
            AsyncHelper.Schedule("Reset Speed On Revive", async () => {
                await UniTask.SwitchToMainThread();
                if (player.Player != null)
                {
                    player.Player.movement.sendPluginSpeedMultiplier(1.0f);
                }
            });

            return Task.CompletedTask;
        }

        public Task HandleEventAsync(object? sender, UnturnedPlayerDeathEvent @event)
        {
            var player = @event.Player;
            var woundedComp = player.Player.gameObject.GetComponent<WoundedPlayerComponent>();

            if (woundedComp != null)
            {
                AsyncHelper.Schedule("Remove Wounded On Death", async () => {
                    await UniTask.SwitchToMainThread();
                    if (player.Player != null)
                    {
                        var comp = player.Player.gameObject.GetComponent<WoundedPlayerComponent>();
                        if (comp != null)
                        {
                            Object.Destroy(comp);
                            await player.PrintMessageAsync(_localizer["DIED"]);
                        }
                    }
                });
            }

            return Task.CompletedTask;
        }
    }
}
