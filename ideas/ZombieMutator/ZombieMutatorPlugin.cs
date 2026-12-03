using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using HarmonyLib;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using OpenMod.API.Plugins;
using OpenMod.Unturned.Plugins;
using SDG.Unturned;
using UnityEngine;

[assembly: PluginMetadata("ZombieMutator", DisplayName = "ZombieMutator", Author = "Danil")]

namespace ZombieMutator
{
    public class ZombieMutationData
    {
        public string Ability { get; set; } = "None";
        public float NextAbilityTime { get; set; } = 0f;
    }

    public class ZombieMutatorPlugin : OpenModUnturnedPlugin
    {
        private readonly IConfiguration m_Configuration;
        private readonly ILogger<ZombieMutatorPlugin> m_Logger;
        private Harmony m_Harmony;

        public static ZombieMutatorPlugin Instance { get; private set; }
        public ZombieMutatorConfiguration Config { get; private set; }

        public static readonly Dictionary<ushort, ZombieMutationData> Mutations = new Dictionary<ushort, ZombieMutationData>();

        public ZombieMutatorPlugin(
            IConfiguration configuration,
            ILogger<ZombieMutatorPlugin> logger,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_Configuration = configuration;
            m_Logger = logger;
            Instance = this;
        }

        protected override UniTask OnLoadAsync()
        {
            Config = new ZombieMutatorConfiguration();
            m_Configuration.Bind(Config);

            m_Harmony = new Harmony("com.danil.zombiemutator");
            m_Harmony.PatchAll();

            m_Logger.LogInformation("ZombieMutator loaded! Ready to randomize world zombies.");
            return UniTask.CompletedTask;
        }

        protected override UniTask OnUnloadAsync()
        {
            m_Harmony?.UnpatchAll();
            m_Harmony = null;
            Mutations.Clear();
            Instance = null;
            return UniTask.CompletedTask;
        }

        public (EZombieSpeciality spec, byte move, byte idle, string ability) GenerateMutation()
        {
            // 1. Pick Visual Speciality
            EZombieSpeciality chosenSpec = WeightedRandomVisual(Config.VisualWeights);

            // 2. Pick Locomotion
            string loc = WeightedRandomString(Config.LocomotionWeights, "Walker");
            byte chosenMove = (byte)UnityEngine.Random.Range(0, 4);
            byte chosenIdle = (byte)UnityEngine.Random.Range(0, 3);

            if (loc.Equals("Sprinter", StringComparison.OrdinalIgnoreCase))
            {
                chosenMove = 5;
                chosenIdle = 4;
            }
            else if (loc.Equals("Crawler", StringComparison.OrdinalIgnoreCase))
            {
                chosenMove = 4;
                chosenIdle = 3;
            }

            // 3. Pick Ability
            string chosenAbility = "None";
            if (Config.Abilities.AllowSpecialAttacks && Config.Abilities.Weights != null)
            {
                chosenAbility = WeightedRandomString(Config.Abilities.Weights, "None");
            }

            return (chosenSpec, chosenMove, chosenIdle, chosenAbility);
        }

        private EZombieSpeciality WeightedRandomVisual(Dictionary<string, int> weights)
        {
            if (weights == null || weights.Count == 0) return EZombieSpeciality.NORMAL;
            int total = 0;
            foreach (var kvp in weights) total += Mathf.Max(0, kvp.Value);
            if (total <= 0) return EZombieSpeciality.NORMAL;

            int roll = UnityEngine.Random.Range(0, total);
            int current = 0;
            foreach (var kvp in weights)
            {
                current += Mathf.Max(0, kvp.Value);
                if (roll < current)
                {
                    if (Enum.TryParse<EZombieSpeciality>(kvp.Key, true, out var spec))
                    {
                        return spec;
                    }
                }
            }
            return EZombieSpeciality.NORMAL;
        }

        private string WeightedRandomString(Dictionary<string, int> weights, string fallback)
        {
            if (weights == null || weights.Count == 0) return fallback;
            int total = 0;
            foreach (var kvp in weights) total += Mathf.Max(0, kvp.Value);
            if (total <= 0) return fallback;

            int roll = UnityEngine.Random.Range(0, total);
            int current = 0;
            foreach (var kvp in weights)
            {
                current += Mathf.Max(0, kvp.Value);
                if (roll < current) return kvp.Key;
            }
            return fallback;
        }
    }

    [HarmonyPatch(typeof(ZombieManager), nameof(ZombieManager.addZombie))]
    public static class ZombieManager_AddZombie_Patch
    {
        [HarmonyPrefix]
        public static void Prefix(ref byte speciality, ref byte move, ref byte idle)
        {
            var plugin = ZombieMutatorPlugin.Instance;
            if (plugin == null || !plugin.Config.Enabled) return;

            if (UnityEngine.Random.value <= plugin.Config.MutationChance)
            {
                var (mutSpec, mutMove, mutIdle, _) = plugin.GenerateMutation();
                speciality = (byte)mutSpec;
                move = mutMove;
                idle = mutIdle;
            }
        }

        [HarmonyPostfix]
        public static void Postfix(byte bound)
        {
            var plugin = ZombieMutatorPlugin.Instance;
            if (plugin == null || !plugin.Config.Enabled) return;

            var region = ZombieManager.regions[bound];
            if (region.zombies.Count == 0) return;

            // Ambient Zone Modifiers:
            if (plugin.Config.RadioactiveZoneChance > 0f && !region.isRadioactive)
            {
                if (UnityEngine.Random.value <= plugin.Config.RadioactiveZoneChance)
                {
                    region.isRadioactive = true;
                }
            }

            if (plugin.Config.AlwaysFullMoonRedEyes && !LightingManager.isFullMoon)
            {
                LightingManager.isFullMoon = true;
            }

            Zombie spawnedZombie = region.zombies[region.zombies.Count - 1];
            if (spawnedZombie == null) return;

            // Generate assigned ability
            if (plugin.Config.Abilities.AllowSpecialAttacks && plugin.Config.Abilities.Weights != null)
            {
                string ability = plugin.Config.Abilities.Weights.Count > 0
                    ? plugin.GenerateMutation().ability
                    : "None";

                if (!string.Equals(ability, "None", StringComparison.OrdinalIgnoreCase))
                {
                    float firstCooldown = UnityEngine.Random.Range(
                        plugin.Config.Abilities.AttackCooldownMin,
                        plugin.Config.Abilities.AttackCooldownMax);

                    ZombieMutatorPlugin.Mutations[spawnedZombie.id] = new ZombieMutationData
                    {
                        Ability = ability,
                        NextAbilityTime = Time.time + firstCooldown
                    };
                }
            }
        }
    }

    [HarmonyPatch(typeof(Zombie), nameof(Zombie.tick))]
    public static class Zombie_Tick_Mutator_Patch
    {
        [HarmonyPostfix]
        public static void Postfix(Zombie __instance)
        {
            if (__instance == null || __instance.isDead || !Provider.isServer) return;

            var plugin = ZombieMutatorPlugin.Instance;
            if (plugin == null || !plugin.Config.Enabled) return;

            if (!ZombieMutatorPlugin.Mutations.TryGetValue(__instance.id, out var data)) return;
            if (string.Equals(data.Ability, "None", StringComparison.OrdinalIgnoreCase)) return;

            if (Time.time < data.NextAbilityTime) return;
            if (__instance.player == null) return;

            float dist = Vector3.Distance(__instance.transform.position, __instance.player.transform.position);
            if (dist < 4.0f || dist > 26.0f) return;

            // Trigger active mutant ability
            data.NextAbilityTime = Time.time + UnityEngine.Random.Range(
                plugin.Config.Abilities.AttackCooldownMin,
                plugin.Config.Abilities.AttackCooldownMax);

            ExecuteMutantAbility(__instance, data.Ability).Forget();
        }

        private static async UniTaskVoid ExecuteMutantAbility(Zombie zombie, string ability)
        {
            if (zombie == null || zombie.isDead) return;

            switch (ability.ToLowerInvariant())
            {
                case "boulder":
                    ZombieManager.sendZombieThrow(zombie);
                    await UniTask.Delay(TimeSpan.FromMilliseconds(700));
                    await UniTask.SwitchToMainThread();
                    if (zombie != null && !zombie.isDead && zombie.player != null)
                    {
                        Vector3 dir = (zombie.player.transform.position - zombie.transform.position).normalized;
                        ZombieManager.sendZombieBoulder(zombie, zombie.transform.position + Vector3.up * 1.8f, dir);
                    }
                    break;

                case "firebreath":
                    EZombieSpeciality oldSpec = zombie.speciality;
                    ZombieManager.sendZombieSpeciality(zombie, EZombieSpeciality.BOSS_FIRE);
                    ZombieManager.sendZombieBreath(zombie);
                    await UniTask.Delay(TimeSpan.FromMilliseconds(2200));
                    await UniTask.SwitchToMainThread();
                    if (zombie != null && !zombie.isDead)
                    {
                        ZombieManager.sendZombieSpeciality(zombie, oldSpec);
                    }
                    break;

                case "lightning":
                    ZombieManager.sendZombieCharge(zombie);
                    await UniTask.Delay(TimeSpan.FromMilliseconds(600));
                    await UniTask.SwitchToMainThread();
                    if (zombie != null && !zombie.isDead && zombie.player != null)
                    {
                        Vector3 dir = (zombie.player.transform.position - zombie.transform.position).normalized;
                        ZombieManager.sendZombieSpark(zombie, zombie.player.transform.position);
                    }
                    break;

                case "stomp":
                    ZombieManager.sendZombieStomp(zombie);
                    break;

                case "spit":
                    ZombieManager.sendZombieSpit(zombie);
                    await UniTask.Delay(TimeSpan.FromMilliseconds(500));
                    await UniTask.SwitchToMainThread();
                    if (zombie != null && !zombie.isDead && zombie.player != null)
                    {
                        Vector3 dir = (zombie.player.transform.position - zombie.transform.position).normalized;
                        ZombieManager.sendZombieAcid(zombie, zombie.transform.position + Vector3.up * 1.5f, dir);
                    }
                    break;
            }
        }
    }
}
