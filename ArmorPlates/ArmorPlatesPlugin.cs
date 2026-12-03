using System;
using System.Collections.Generic;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Localization;
using OpenMod.API.Plugins;
using OpenMod.Unturned.Plugins;
using SDG.Unturned;
using Steamworks;
using UnityEngine;
using HarmonyLib;
using Cysharp.Threading.Tasks;

using System.Threading.Tasks;
using OpenMod.API.Eventing;
using OpenMod.Unturned.Players.Life.Events;

[assembly: PluginMetadata("ArmorPlates", DisplayName = "ArmorPlates", Author = "danil", Description = "Armor Plate system for Unturned")]

namespace ArmorPlates
{
    public class ArmorPlatesUpdateHandler : MonoBehaviour
    {
        private ArmorPlatesPlugin m_Plugin;

        public void Init(ArmorPlatesPlugin plugin)
        {
            m_Plugin = plugin;
        }

        private void Update()
        {
            if (m_Plugin != null)
            {
                m_Plugin.ExternalUpdate();
            }
        }
    }

    public class ArmorPlatesPlugin : OpenModUnturnedPlugin, IEventListener<UnturnedPlayerSpawnedEvent>
    {
        public static ArmorPlatesPlugin Instance { get; private set; }
        private readonly ILogger<ArmorPlatesPlugin> m_Logger;
        private readonly IConfiguration m_Configuration;
        private readonly IStringLocalizer m_StringLocalizer;
        private Harmony m_Harmony;
        private readonly Dictionary<CSteamID, DateTime> m_LastReplenish = new Dictionary<CSteamID, DateTime>();
        private GameObject m_UpdateGameObject;

        public new ArmorPlatesConfiguration Configuration => m_Configuration.Get<ArmorPlatesConfiguration>();

        public ArmorPlatesPlugin(
            IServiceProvider serviceProvider,
            ILogger<ArmorPlatesPlugin> logger,
            IConfiguration configuration,
            IStringLocalizer stringLocalizer) : base(serviceProvider)
        {
            Instance = this;
            m_Logger = logger;
            m_Configuration = configuration;
            m_StringLocalizer = stringLocalizer;
        }

        protected override async UniTask OnLoadAsync()
        {
            m_Logger.LogInformation("ArmorPlates plugin is loading...");

            m_Harmony = new Harmony("com.armorplates.plugin");
            m_Harmony.PatchAll(typeof(ArmorPlatesPlugin).Assembly);

            DamageTool.damagePlayerRequested += OnDamagePlayerRequested;
            PlayerInput.onPluginKeyTick += OnPluginKeyTick;
            
            // Register update loop for UI sync
            m_UpdateGameObject = new GameObject("ArmorPlatesUpdateHandler");
            UnityEngine.Object.DontDestroyOnLoad(m_UpdateGameObject);
            var handler = m_UpdateGameObject.AddComponent<ArmorPlatesUpdateHandler>();
            handler.Init(this);

            // Add component to existing players
            foreach (var steamPlayer in Provider.clients)
            {
                AddArmorComponent(steamPlayer.player);
            }

            m_Logger.LogInformation("ArmorPlates plugin loaded successfully.");
        }

        private void AddArmorComponent(Player player)
        {
            if (player == null) return;
            var component = player.gameObject.GetComponent<ArmorPlatesComponent>();
            if (component == null)
            {
                component = player.gameObject.AddComponent<ArmorPlatesComponent>();
                component.Init(player);
            }
        }

        public async Task HandleEventAsync(object? sender, UnturnedPlayerSpawnedEvent @event)
        {
            AddArmorComponent(@event.Player.Player);
            await Task.CompletedTask;
        }

        protected override async UniTask OnUnloadAsync()
        {
            DamageTool.damagePlayerRequested -= OnDamagePlayerRequested;
            PlayerInput.onPluginKeyTick -= OnPluginKeyTick;

            if (m_UpdateGameObject != null)
            {
                UnityEngine.Object.Destroy(m_UpdateGameObject);
            }

            if (m_Harmony != null)
            {
                m_Harmony.UnpatchAll("com.armorplates.plugin");
            }

            if (m_Logger != null)
            {
                m_Logger.LogInformation("ArmorPlates plugin unloaded.");
            }
        }

        public void ExternalUpdate()
        {
            OnUpdate();
        }

        private void OnDamagePlayerRequested(ref DamagePlayerParameters parameters, ref bool shouldAllow)
        {
            if (parameters.player == null || parameters.damage <= 0) return;

            // Only protect against physical/external damage causes
            switch (parameters.cause)
            {
                case EDeathCause.GUN:
                case EDeathCause.MELEE:
                case EDeathCause.ZOMBIE:
                case EDeathCause.ANIMAL:
                case EDeathCause.PUNCH:
                case EDeathCause.ROADKILL:
                case EDeathCause.GRENADE:
                case EDeathCause.SHRED:
                case EDeathCause.LANDMINE:
                case EDeathCause.MISSILE:
                case EDeathCause.CHARGE:
                case EDeathCause.SPLASH:
                case EDeathCause.SENTRY:
                case EDeathCause.ACID:
                case EDeathCause.BOULDER:
                case EDeathCause.SPIT:
                case EDeathCause.SPARK:
                    break;
                default:
                    return; // Don't protect against bleeding, hunger, fall damage, etc.
            }

            var component = parameters.player.GetComponent<ArmorPlatesComponent>();
            if (component == null || component.CurrentArmor <= 0) return;

            // Calculate total damage before armor plates
            float totalDamage = parameters.damage * parameters.times;
            if (totalDamage <= 0) return;

            m_Logger.LogDebug($"Intercepting damage for {parameters.player.name}. Total Damage: {totalDamage}, Current Armor: {component.CurrentArmor}");

            if (component.CurrentArmor >= totalDamage)
            {
                // Armor absorbs all damage
                component.SetArmor(component.CurrentArmor - Mathf.FloorToInt(totalDamage));
                parameters.damage = 0;
                parameters.times = 0;

                // Play armor hit effect if configured
                if (Configuration.ArmorHitEffectId != 0)
                {
                    EffectManager.triggerEffect(new TriggerEffectParameters(Configuration.ArmorHitEffectId)
                    {
                        relevantDistance = 16f,
                        position = parameters.player.transform.position
                    });
                }
            }
            else
            {
                // Armor absorbs partial damage
                float remainingDamage = totalDamage - component.CurrentArmor;
                component.SetArmor(0);
                
                // Update parameters to reflect remaining damage
                parameters.damage = remainingDamage;
                parameters.times = 1; // Since we already multiplied by times

                // Play armor break effect if configured
                if (Configuration.ArmorBreakEffectId != 0)
                {
                    EffectManager.triggerEffect(new TriggerEffectParameters(Configuration.ArmorBreakEffectId)
                    {
                        relevantDistance = 16f,
                        position = parameters.player.transform.position
                    });
                }
            }
        }

        private void OnPluginKeyTick(Player player, uint simulation, byte key, bool state)
        {
            if (!state) return; // Only on key down

            var config = m_Configuration.Get<ArmorPlatesConfiguration>();
            if (config == null) return;

            // Map key index to config
            // Hotkey1 = 0, Hotkey2 = 1, Hotkey3 = 2, Hotkey4 = 3
            bool isReplenishKey = false;
            switch (config.ReplenishKey.ToLower())
            {
                case "hotkey1": isReplenishKey = (key == 0); break;
                case "hotkey2": isReplenishKey = (key == 1); break;
                case "hotkey3": isReplenishKey = (key == 2); break;
                case "hotkey4": isReplenishKey = (key == 3); break;
            }

            if (isReplenishKey)
            {
                ReplenishArmor(player);
            }
        }

        private void OnUpdate()
        {
            foreach (var steamPlayer in Provider.clients)
            {
                var player = steamPlayer.player;
                if (player == null) continue;

                var component = player.GetComponent<ArmorPlatesComponent>();
                if (component != null)
                {
                    component.SyncStats(false);
                }
            }
        }

        public void ReplenishArmor(Player player)
        {
            if (player == null || player.life == null || player.life.isDead)
            {
                m_Logger.LogDebug($"ReplenishArmor: Player is null or dead.");
                return;
            }

            var component = player.GetComponent<ArmorPlatesComponent>();
            if (component == null)
            {
                m_Logger.LogWarning($"ReplenishArmor: ArmorPlatesComponent not found on player {player.name}!");
                return;
            }

            var config = m_Configuration.Get<ArmorPlatesConfiguration>();
            if (config == null) return;

            m_Logger.LogInformation($"Player {player.name} attempting to replenish armor. Current: {component.CurrentArmor}");

            if (component.CurrentArmor >= config.MaxArmor)
            {
                ChatManager.serverSendMessage(m_StringLocalizer["messages:armor_full"], Color.red, null, player.channel.owner, EChatMode.WELCOME, null, true);
                return;
            }

            // Cooldown check
            var steamId = player.channel.owner.playerID.steamID;
            if (m_LastReplenish.TryGetValue(steamId, out var lastTime))
            {
                if ((DateTime.Now - lastTime).TotalSeconds < config.ReplenishCooldown)
                {
                    m_Logger.LogDebug($"ReplenishArmor: Cooldown active for {player.name}");
                    return;
                }
            }

            // Check for scrap in inventory
            var inventory = player.inventory;
            bool found = false;
            byte foundPage = 0;
            byte foundIndex = 0;

            for (byte page = 0; page < PlayerInventory.PAGES - 2; page++)
            {
                var items = inventory.getItemCount(page);
                for (byte i = 0; i < items; i++)
                {
                    var jar = inventory.getItem(page, i);
                    if (jar != null && jar.item != null && jar.item.id == config.PlateItemId)
                    {
                        foundPage = page;
                        foundIndex = i;
                        found = true;
                        break;
                    }
                }
                if (found) break;
            }

            if (found)
            {
                // Unequip item and play animation
                player.equipment.dequip();
                player.animator.sendGesture(EPlayerGesture.POINT, true);

                inventory.removeItem(foundPage, foundIndex);
                
                int newArmor = Mathf.Min(component.CurrentArmor + config.ArmorPerPlate, config.MaxArmor);
                component.SetArmor(newArmor);
                
                m_LastReplenish[steamId] = DateTime.Now;

                // Play replenish effect
                if (config.ReplenishEffectId != 0)
                {
                    EffectManager.triggerEffect(new TriggerEffectParameters(config.ReplenishEffectId)
                    {
                        relevantDistance = 16f,
                        position = player.transform.position
                    });
                }
                else
                {
                    // Default sound (ID 63 is a generic reload sound)
                    EffectManager.triggerEffect(new TriggerEffectParameters(63)
                    {
                        relevantDistance = 16f,
                        position = player.transform.position
                    });
                }
                
                ChatManager.serverSendMessage(m_StringLocalizer["messages:armor_replenished", new { Amount = newArmor }], Color.green, null, player.channel.owner, EChatMode.WELCOME, null, true);
                m_Logger.LogInformation($"Player {player.name} replenished armor. New armor: {newArmor}");
            }
            else
            {
                m_Logger.LogInformation($"Player {player.name} has no plates (Item ID: {config.PlateItemId})");
                ChatManager.serverSendMessage(m_StringLocalizer["messages:no_plates"], Color.red, null, player.channel.owner, EChatMode.WELCOME, null, true);
            }
        }
    }

    // Support for the "Reload" key via Harmony patching
    [HarmonyPatch(typeof(UseableGun))]
    public static class UseableGun_Reload_Patch
    {
        [HarmonyPrefix]
        [HarmonyPatch("ReceiveAttachMagazine")]
        public static void ReceiveAttachMagazine_Prefix(UseableGun __instance)
        {
            HandleReload(__instance);
        }

        [HarmonyPrefix]
        [HarmonyPatch("ReceiveAttachBarrel")]
        public static void ReceiveAttachBarrel_Prefix(UseableGun __instance)
        {
            HandleReload(__instance);
        }

        [HarmonyPrefix]
        [HarmonyPatch("askReload")]
        public static void askReload_Prefix(UseableGun __instance)
        {
            HandleReload(__instance);
        }

        private static void HandleReload(UseableGun __instance)
        {
            var player = __instance.player;
            if (player == null) return;

            var config = ArmorPlatesPlugin.Instance.Configuration;
            if (config != null && config.ReplenishKey.Equals("Reload", StringComparison.OrdinalIgnoreCase))
            {
                ArmorPlatesPlugin.Instance.ReplenishArmor(player);
            }
        }
    }

    // Disable suffocation damage if it's actually armor
    [HarmonyPatch(typeof(PlayerLife))]
    public static class PlayerLife_Oxygen_Patch
    {
        [HarmonyPrefix]
        [HarmonyPatch("askSuffocate")]
        public static bool askSuffocate_Prefix(PlayerLife __instance)
        {
            // If the player has our armor component, we handle oxygen manually
            var component = __instance.GetComponent<ArmorPlatesComponent>();
            if (component != null)
            {
                return false; // Don't let the game decrease oxygen automatically
            }
            return true;
        }

        [HarmonyPrefix]
        [HarmonyPatch("askBreath")]
        public static bool askBreath_Prefix(PlayerLife __instance)
        {
            var component = __instance.GetComponent<ArmorPlatesComponent>();
            if (component != null)
            {
                return false; // Don't let the game increase oxygen automatically
            }
            return true;
        }

        [HarmonyPrefix]
        [HarmonyPatch("SimulateOxygenFrame")]
        public static bool SimulateOxygenFrame_Prefix(PlayerLife __instance)
        {
            var component = __instance.GetComponent<ArmorPlatesComponent>();
            if (component != null)
            {
                // We don't want the player to take suffocation damage when oxygen (armor) is 0
                // and we don't want the game to automatically regenerate oxygen
                return false;
            }
            return true;
        }

        [HarmonyPrefix]
        [HarmonyPatch("SimulateStaminaFrame")]
        public static bool SimulateStaminaFrame_Prefix(PlayerLife __instance)
        {
            var config = ArmorPlatesPlugin.Instance.Configuration;
            if (config != null && config.InfiniteStamina)
            {
                // Set stamina to 100 and skip original logic
                var field = typeof(PlayerLife).GetField("_stamina", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (field != null)
                {
                    field.SetValue(__instance, (byte)100);
                }
                return false; 
            }
            return true;
        }
    }
}
