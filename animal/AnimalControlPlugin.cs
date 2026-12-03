#nullable enable
using System;
using System.Collections.Generic;
using System.Reflection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using OpenMod.API.Plugins;
using OpenMod.Unturned.Plugins;
using Cysharp.Threading.Tasks;
using HarmonyLib;
using SDG.Unturned;
using Steamworks;
using UnityEngine;

[assembly: PluginMetadata("AnimalControl", DisplayName = "Animal Control Plugin")]

namespace AnimalControl
{
    public class AnimalControlPlugin : OpenModUnturnedPlugin
    {
        private readonly ILogger<AnimalControlPlugin> m_Logger;
        public static AnimalControlPlugin? Instance { get; private set; }

        private readonly Dictionary<CSteamID, AnimalControlComponent> m_ActiveControls = new();
        private Harmony? m_Harmony;

        public AnimalControlPlugin(
            ILogger<AnimalControlPlugin> logger,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_Logger = logger;
            Instance = this;
        }

        protected override UniTask OnLoadAsync()
        {
            try
            {
                m_Harmony = new Harmony("com.animalcontrol.plugin");
                m_Harmony.PatchAll(Assembly.GetExecutingAssembly());
                m_Logger.LogInformation("AnimalControl Harmony patches (Vanish & Ghost) applied successfully!");
            }
            catch (Exception ex)
            {
                m_Logger.LogError(ex, "Failed to apply AnimalControl Harmony patches.");
            }

            m_Logger.LogInformation("AnimalControl plugin loaded successfully!");
            return UniTask.CompletedTask;
        }

        protected override async UniTask OnUnloadAsync()
        {
            await UniTask.SwitchToMainThread();
            foreach (var kvp in m_ActiveControls)
            {
                if (kvp.Value != null)
                {
                    kvp.Value.StopControl();
                }
            }
            m_ActiveControls.Clear();

            try
            {
                m_Harmony?.UnpatchAll("com.animalcontrol.plugin");
            }
            catch (Exception ex)
            {
                m_Logger.LogError(ex, "Failed to unpatch Harmony.");
            }

            m_Logger.LogInformation("AnimalControl plugin unloaded!");
        }

        public bool IsControlling(CSteamID steamId)
        {
            return m_ActiveControls.ContainsKey(steamId);
        }

        public bool IsControlling(Player player)
        {
            return m_ActiveControls.ContainsKey(player.channel.owner.playerID.steamID);
        }

        public float GetSpeedMultiplier(ushort animalId)
        {
            try
            {
                return animalId switch
                {
                    3 => Configuration.GetValue<float>("WolfSpeedMultiplier", 1.1f),
                    5 => Configuration.GetValue<float>("BearSpeedMultiplier", 0.95f),
                    6 => Configuration.GetValue<float>("CowSpeedMultiplier", 0.8f),
                    _ => Configuration.GetValue<float>("DefaultSpeedMultiplier", 1.0f)
                };
            }
            catch
            {
                return 1.0f;
            }
        }

        public float GetForwardDistance()
        {
            try
            {
                return Configuration.GetValue<float>("ForwardDistance", 2.4f);
            }
            catch
            {
                return 2.4f;
            }
        }

        public float GetLeadCompensation()
        {
            try
            {
                return Configuration.GetValue<float>("NetworkLeadCompensation", 0.0f);
            }
            catch
            {
                return 0.0f;
            }
        }

        public void StopControl(Player player)
        {
            var steamId = player.channel.owner.playerID.steamID;
            if (m_ActiveControls.TryGetValue(steamId, out var component))
            {
                if (component != null)
                {
                    component.StopControl();
                }
                m_ActiveControls.Remove(steamId);
            }
        }

        public bool StartControl(Player player, ushort animalId)
        {
            var steamId = player.channel.owner.playerID.steamID;

            // Stop existing control if any
            if (m_ActiveControls.TryGetValue(steamId, out var existing))
            {
                if (existing != null)
                {
                    existing.StopControl();
                }
                m_ActiveControls.Remove(steamId);
            }

            // Spawn animal right at the player's position
            Vector3 spawnPos = player.transform.position;
            int countBefore = AnimalManager.animals.Count;

            AnimalManager.spawnAnimal(animalId, spawnPos, player.transform.rotation);

            // Locate newly spawned or revived animal
            Animal? targetAnimal = null;
            if (AnimalManager.animals.Count > countBefore)
            {
                targetAnimal = AnimalManager.animals[AnimalManager.animals.Count - 1];
            }
            else
            {
                float closestDist = float.MaxValue;
                for (int i = 0; i < AnimalManager.animals.Count; i++)
                {
                    var a = AnimalManager.animals[i];
                    if (a != null && a.id == animalId && !a.isDead)
                    {
                        float dist = Vector3.Distance(a.transform.position, spawnPos);
                        if (dist < closestDist)
                        {
                            closestDist = dist;
                            targetAnimal = a;
                        }
                    }
                }
            }

            if (targetAnimal == null)
            {
                m_Logger.LogWarning("Failed to locate spawned animal {AnimalId} near {Position}", animalId, spawnPos);
                return false;
            }

            float speedMult = GetSpeedMultiplier(animalId);
            float forwardDist = GetForwardDistance();
            float leadComp = GetLeadCompensation();

            var controlComponent = targetAnimal.gameObject.AddComponent<AnimalControlComponent>();
            controlComponent.Initialize(player, targetAnimal, speedMult, forwardDist, leadComp);

            m_ActiveControls[steamId] = controlComponent;
            return true;
        }
    }
}
