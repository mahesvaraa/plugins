using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using OpenMod.API.Permissions;
using OpenMod.API.Plugins;
using OpenMod.Unturned.Plugins;
using OpenMod.Unturned.Users;
using SDG.NetPak;
using SDG.NetTransport;
using SDG.Unturned;
using Steamworks;
using UnityEngine;

[assembly: PluginMetadata("MegaPunch", DisplayName = "MegaPunch", Author = "Danil", Website = "https://github.com/danil/MegaPunch")]

namespace MegaPunch
{
    public static class DamageHelper
    {
        public static void ExplodeSafe(
            Vector3 point,
            float radius,
            EDeathCause cause,
            Player caster,
            float playerDamage,
            float zombieDamage,
            float animalDamage,
            float barricadeDamage,
            float structureDamage,
            float vehicleDamage,
            float resourceDamage,
            float objectDamage,
            EExplosionDamageType damageType,
            float alertRadius,
            bool playImpactEffect,
            bool penetrateBuildables,
            EDamageOrigin damageOrigin)
        {
            var life = caster?.life;
            byte hpBefore = life != null ? life.health : (byte)100;
            bool wasBleeding = life != null && life.isBleeding;
            bool wasBroken = life != null && life.isBroken;
            CSteamID killer = caster != null ? caster.channel.owner.playerID.steamID : CSteamID.Nil;

            DamageTool.explode(
                point,
                radius,
                cause,
                killer,
                playerDamage,
                zombieDamage,
                animalDamage,
                barricadeDamage,
                structureDamage,
                vehicleDamage,
                resourceDamage,
                objectDamage,
                out var _,
                damageType,
                alertRadius,
                playImpactEffect,
                penetrateBuildables,
                damageOrigin);

            // Revert any self-damage inflicted onto the caster by their own ability
            if (life != null && life.IsAlive)
            {
                if (life.health < hpBefore)
                {
                    life.askHeal((byte)(hpBefore - life.health), healBleeding: !wasBleeding, healBroken: !wasBroken);
                }
                if (!wasBleeding && life.isBleeding)
                {
                    life.serverSetBleeding(false);
                }
                if (!wasBroken && life.isBroken)
                {
                    life.serverSetLegsBroken(false);
                }
            }
        }
    }

    public class BoulderImpactHelper : MonoBehaviour
    {
        public Player Thrower;
        public float Radius = 5.0f;
        public float PlayerDamage = 65.0f;
        public float ZombieDamage = 180.0f;
        public float BarricadeDamage = 250.0f;
        public float VehicleDamage = 200.0f;

        private bool isImpacted;
        private Vector3 lastPos;
        private float spawnTime;

        private void Awake()
        {
            lastPos = transform.position;
            spawnTime = Time.time;
        }

        private void FixedUpdate()
        {
            lastPos = transform.position;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (isImpacted || other == null || other.isTrigger || other.transform.CompareTag("Agent"))
            {
                return;
            }

            // Never trigger impact on the throwing player
            if (Thrower != null && (other.transform == Thrower.transform || other.transform.IsChildOf(Thrower.transform)))
            {
                return;
            }

            // Grace period against self
            if (Time.time - spawnTime < 0.25f && other.CompareTag("Player"))
            {
                Player hitPlayer = DamageTool.getPlayer(other.transform);
                if (hitPlayer == Thrower)
                {
                    return;
                }
            }

            isImpacted = true;

            if (Provider.isServer)
            {
                DamageHelper.ExplodeSafe(
                    lastPos,
                    Radius,
                    EDeathCause.BOULDER,
                    Thrower,
                    PlayerDamage,
                    ZombieDamage,
                    ZombieDamage * 0.7f,
                    BarricadeDamage,
                    BarricadeDamage,
                    VehicleDamage,
                    100f,
                    100f,
                    EExplosionDamageType.CONVENTIONAL,
                    32f,
                    playImpactEffect: true,
                    penetrateBuildables: false,
                    EDamageOrigin.Mega_Zombie_Boulder);

                EffectAsset effectAsset = Assets.find(Boulder.Metal_2_Ref);
                if (effectAsset != null)
                {
                    TriggerEffectParameters parameters = new TriggerEffectParameters(effectAsset)
                    {
                        position = lastPos,
                        relevantDistance = EffectManager.LARGE,
                        reliable = true
                    };
                    EffectManager.triggerEffect(parameters);
                }
            }

            if (transform.parent != null)
            {
                Destroy(transform.parent.gameObject);
            }
        }
    }

    public class AcidImpactHelper : MonoBehaviour
    {
        public Player Thrower;
        public float Radius = 4.0f;
        public float PlayerDamage = 35.0f;
        public float ZombieDamage = 90.0f;
        public float BarricadeDamage = 50.0f;
        public float VehicleDamage = 50.0f;
        public Guid EffectGuid;

        private bool isImpacted;
        private Vector3 lastPos;
        private float spawnTime;

        private void Awake()
        {
            lastPos = transform.position;
            spawnTime = Time.time;
        }

        private void FixedUpdate()
        {
            lastPos = transform.position;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (isImpacted || other == null || other.isTrigger || other.transform.CompareTag("Agent"))
            {
                return;
            }

            // Never trigger impact on the throwing player
            if (Thrower != null && (other.transform == Thrower.transform || other.transform.IsChildOf(Thrower.transform)))
            {
                return;
            }

            // Grace period against self
            if (Time.time - spawnTime < 0.25f && other.CompareTag("Player"))
            {
                Player hitPlayer = DamageTool.getPlayer(other.transform);
                if (hitPlayer == Thrower)
                {
                    return;
                }
            }

            isImpacted = true;

            if (Provider.isServer)
            {
                DamageHelper.ExplodeSafe(
                    lastPos,
                    Radius,
                    EDeathCause.ACID,
                    Thrower,
                    PlayerDamage,
                    ZombieDamage,
                    ZombieDamage * 0.7f,
                    BarricadeDamage,
                    BarricadeDamage,
                    VehicleDamage,
                    0f,
                    0f,
                    EExplosionDamageType.ZOMBIE_ACID,
                    20f,
                    playImpactEffect: true,
                    penetrateBuildables: false,
                    EDamageOrigin.Radioactive_Zombie_Explosion);

                EffectAsset effectAsset = Assets.find<EffectAsset>(EffectGuid);
                if (effectAsset != null)
                {
                    TriggerEffectParameters parameters = new TriggerEffectParameters(effectAsset)
                    {
                        position = lastPos,
                        relevantDistance = EffectManager.LARGE,
                        reliable = true
                    };
                    EffectManager.triggerEffect(parameters);
                }
            }

            if (transform.parent != null)
            {
                Destroy(transform.parent.gameObject);
            }
        }
    }

    public class MegaPunchPlugin : OpenModUnturnedPlugin
    {
        public static MegaPunchPlugin Instance { get; private set; }
        public MegaPunchConfiguration ConfigurationInstance { get; private set; }

        private readonly IUnturnedUserDirectory m_UserDirectory;
        private readonly IPermissionChecker m_PermissionChecker;

        private readonly Dictionary<ulong, float> m_Cooldowns = new Dictionary<ulong, float>();
        private readonly Dictionary<ulong, PunchAbility> m_PlayerAbilities = new Dictionary<ulong, PunchAbility>();

        // Static RPC delegates for client projectile spawns
        private static ClientStaticMethod<byte, ushort, Vector3, Vector3> s_SendZombieBoulder;
        private static ClientStaticMethod<byte, ushort, Vector3, Vector3> s_SendZombieAcid;
        private static ClientStaticMethod<byte, ushort> s_SendZombieStomp;

        // Built-in Effect References
        private static readonly AssetReference<EffectAsset> Zombie_3_Ref = new AssetReference<EffectAsset>("ae477aac40b64d3c8ce8e538daffecf5"); // Acid Puddle
        private static readonly AssetReference<EffectAsset> Zombie_4_Ref = new AssetReference<EffectAsset>("9fd759eda4b746dfb9f2599bf8f27219"); // Spark Line
        private static readonly AssetReference<EffectAsset> Zombie_5_Ref = new AssetReference<EffectAsset>("50872061be8e411ea28780fcb7aa7cef"); // Stomp Wave
        private static readonly AssetReference<EffectAsset> Zombie_6_Ref = new AssetReference<EffectAsset>("23363b069ad740819f1d7131656f8ca7"); // Spark Impact

        public MegaPunchPlugin(
            IServiceProvider serviceProvider,
            IUnturnedUserDirectory userDirectory,
            IPermissionChecker permissionChecker) : base(serviceProvider)
        {
            Instance = this;
            m_UserDirectory = userDirectory;
            m_PermissionChecker = permissionChecker;
        }

        protected override async UniTask OnLoadAsync()
        {
            ConfigurationInstance = Configuration.Get<MegaPunchConfiguration>() ?? new MegaPunchConfiguration();

            s_SendZombieBoulder = ClientStaticMethod<byte, ushort, Vector3, Vector3>.Get(ZombieManager.ReceiveZombieBoulder);
            s_SendZombieAcid = ClientStaticMethod<byte, ushort, Vector3, Vector3>.Get(ZombieManager.ReceiveZombieAcid);
            s_SendZombieStomp = ClientStaticMethod<byte, ushort>.Get(ZombieManager.ReceiveZombieStomp);

            PlayerEquipment.OnPunch_Global += OnPlayerPunch;

            Logger.LogInformation("MegaPunch plugin loaded successfully!");
            await UniTask.CompletedTask;
        }

        protected override async UniTask OnUnloadAsync()
        {
            PlayerEquipment.OnPunch_Global -= OnPlayerPunch;
            m_Cooldowns.Clear();
            m_PlayerAbilities.Clear();

            Logger.LogInformation("MegaPunch plugin unloaded.");
            await UniTask.CompletedTask;
        }

        public PunchAbility GetPlayerAbility(ulong steamId)
        {
            if (m_PlayerAbilities.TryGetValue(steamId, out var ability))
            {
                return ability;
            }
            return ConfigurationInstance?.DefaultAbility ?? PunchAbility.Boulder;
        }

        public void SetPlayerAbility(ulong steamId, PunchAbility ability)
        {
            m_PlayerAbilities[steamId] = ability;
        }

        private void OnPlayerPunch(PlayerEquipment equipment, EPlayerPunch punch)
        {
            if (!Provider.isServer || equipment == null || equipment.player == null)
            {
                return;
            }

            var config = ConfigurationInstance;
            if (config == null || !config.Enabled)
            {
                return;
            }

            if (config.RequireEmptyHands && equipment.asset != null)
            {
                return;
            }

            var player = equipment.player;
            ulong steamId = player.channel.owner.playerID.steamID.m_SteamID;

            var ability = GetPlayerAbility(steamId);
            if (ability == PunchAbility.None)
            {
                return;
            }

            // Cooldown check
            if (m_Cooldowns.TryGetValue(steamId, out float lastTime))
            {
                if (Time.time - lastTime < config.CooldownSeconds)
                {
                    return;
                }
            }

            // Stamina check
            if (config.StaminaCost > 0)
            {
                if (player.life.stamina < config.StaminaCost)
                {
                    return;
                }
            }

            // Permission check
            if (!string.IsNullOrEmpty(config.Permission))
            {
                CheckPermissionAndExecute(player, ability, config).Forget();
                return;
            }

            ExecuteAbility(player, ability, config);
        }

        private async UniTaskVoid CheckPermissionAndExecute(Player player, PunchAbility ability, MegaPunchConfiguration config)
        {
            var user = m_UserDirectory.GetUser(player);
            if (user == null)
            {
                return;
            }

            var grantResult = await m_PermissionChecker.CheckPermissionAsync(user, config.Permission);
            if (grantResult != PermissionGrantResult.Grant)
            {
                return;
            }

            ExecuteAbility(player, ability, config);
        }

        private void ExecuteAbility(Player player, PunchAbility ability, MegaPunchConfiguration config)
        {
            if (player == null || player.life.isDead)
            {
                return;
            }

            ulong steamId = player.channel.owner.playerID.steamID.m_SteamID;
            m_Cooldowns[steamId] = Time.time;

            if (config.StaminaCost > 0)
            {
                player.life.serverModifyStamina(-config.StaminaCost);
            }

            // Forward spawn distance safely outside player collision box
            Vector3 origin = player.look.aim.position + player.look.aim.forward * 2.2f;
            Vector3 direction = player.look.aim.forward;

            switch (ability)
            {
                case PunchAbility.Boulder:
                    ExecuteBoulder(player, origin, direction, config);
                    break;
                case PunchAbility.Acid:
                    ExecuteAcid(player, origin, direction, config);
                    break;
                case PunchAbility.Spark:
                    ExecuteSpark(player, origin, direction, config);
                    break;
                case PunchAbility.Stomp:
                    ExecuteStomp(player, config);
                    break;
            }
        }

        private void ExecuteBoulder(Player player, Vector3 origin, Vector3 direction, MegaPunchConfiguration config)
        {
            Quaternion rotation = Quaternion.LookRotation(direction) * Quaternion.Euler(
                UnityEngine.Random.Range(0, 2) * 180f,
                UnityEngine.Random.Range(0, 2) * 180f,
                UnityEngine.Random.Range(0, 2) * 180f);

            string prefabPath = Dedicator.IsDedicatedServer
                ? "Characters/Mega_Boulder_Projectile_Server"
                : "Characters/Mega_Boulder_Projectile_Client";

            GameObject prefab = Resources.Load<GameObject>(prefabPath)
                             ?? Resources.Load<GameObject>("Characters/Mega_Boulder_Projectile_Server")
                             ?? Resources.Load<GameObject>("Characters/Mega_Boulder_Projectile_Client");

            if (prefab != null)
            {
                Transform boulder = UnityEngine.Object.Instantiate(prefab, origin, rotation).transform;
                boulder.name = "Boulder";
                EffectManager.RegisterDebris(boulder.gameObject);
                boulder.localScale = Vector3.one * config.BoulderScale;

                // Ignore physical collisions with the throwing player
                var playerColliders = player.GetComponentsInChildren<Collider>();
                var boulderColliders = boulder.GetComponentsInChildren<Collider>();
                foreach (var pCol in playerColliders)
                {
                    foreach (var bCol in boulderColliders)
                    {
                        Physics.IgnoreCollision(pCol, bCol, true);
                    }
                }

                Rigidbody rb = boulder.GetComponent<Rigidbody>();
                if (rb != null)
                {
                    rb.AddForce(direction * config.ThrowForce);
                    rb.AddRelativeTorque(
                        UnityEngine.Random.Range(-500f, 500f),
                        UnityEngine.Random.Range(-500f, 500f),
                        UnityEngine.Random.Range(-500f, 500f),
                        ForceMode.Force);
                }

                Transform trap = boulder.Find("Trap");
                if (trap != null)
                {
                    var impactHelper = trap.gameObject.AddComponent<BoulderImpactHelper>();
                    impactHelper.Thrower = player;
                    impactHelper.Radius = config.BoulderRadius;
                    impactHelper.PlayerDamage = config.BoulderPlayerDamage;
                    impactHelper.ZombieDamage = config.BoulderZombieDamage;
                    impactHelper.BarricadeDamage = config.BoulderBarricadeDamage;
                    impactHelper.VehicleDamage = config.BoulderVehicleDamage;
                }

                UnityEngine.Object.Destroy(boulder.gameObject, config.BoulderLifetime);
            }

            if (TryGetAliveZombie(player, out byte bound, out ushort id))
            {
                s_SendZombieBoulder?.Invoke(
                    ENetReliability.Unreliable,
                    Provider.GatherRemoteClientConnections(),
                    bound,
                    id,
                    origin,
                    direction);
            }
        }

        private void ExecuteAcid(Player player, Vector3 origin, Vector3 direction, MegaPunchConfiguration config)
        {
            Quaternion rotation = Quaternion.LookRotation(direction);
            string prefabPath = Dedicator.IsDedicatedServer ? "Characters/Acid_Projectile_Server" : "Characters/Acid_Projectile_Client";
            GameObject prefab = Resources.Load<GameObject>(prefabPath)
                             ?? Resources.Load<GameObject>("Characters/Acid_Projectile_Server")
                             ?? Resources.Load<GameObject>("Characters/Acid_Projectile_Client");

            if (prefab != null)
            {
                Transform acid = UnityEngine.Object.Instantiate(prefab, origin, rotation).transform;
                acid.name = "Acid";
                EffectManager.RegisterDebris(acid.gameObject);
                acid.localScale = Vector3.one * config.BoulderScale;

                // Ignore physical collisions with the throwing player
                var playerColliders = player.GetComponentsInChildren<Collider>();
                var acidColliders = acid.GetComponentsInChildren<Collider>();
                foreach (var pCol in playerColliders)
                {
                    foreach (var aCol in acidColliders)
                    {
                        Physics.IgnoreCollision(pCol, aCol, true);
                    }
                }

                Rigidbody rb = acid.GetComponent<Rigidbody>();
                if (rb != null)
                {
                    rb.AddForce(direction * (config.ThrowForce * 0.75f));
                }

                Transform trap = acid.Find("Trap");
                if (trap != null)
                {
                    var impactHelper = trap.gameObject.AddComponent<AcidImpactHelper>();
                    impactHelper.Thrower = player;
                    impactHelper.Radius = config.AcidRadius;
                    impactHelper.PlayerDamage = config.AcidPlayerDamage;
                    impactHelper.ZombieDamage = config.AcidZombieDamage;
                    impactHelper.BarricadeDamage = config.AcidBarricadeDamage;
                    impactHelper.VehicleDamage = config.AcidVehicleDamage;
                    impactHelper.EffectGuid = Zombie_3_Ref.GUID;
                }

                UnityEngine.Object.Destroy(acid.gameObject, config.BoulderLifetime);
            }

            if (TryGetAliveZombie(player, out byte bound, out ushort id))
            {
                s_SendZombieAcid?.Invoke(
                    ENetReliability.Unreliable,
                    Provider.GatherRemoteClientConnections(),
                    bound,
                    id,
                    origin,
                    direction);
            }
        }

        private void ExecuteSpark(Player player, Vector3 origin, Vector3 direction, MegaPunchConfiguration config)
        {
            Ray ray = new Ray(player.look.aim.position, player.look.aim.forward);
            RaycastInfo info = DamageTool.raycast(ray, 60f, RayMasks.DAMAGE_CLIENT, player);

            Vector3 target;
            Vector3 hitNormal;

            if (info.transform != null)
            {
                target = info.point;
                hitNormal = info.normal;

                // Direct strike damage
                if (info.zombie != null)
                {
                    DamageTool.damageZombie(new DamageZombieParameters(info.zombie, direction, config.SparkZombieDamage)
                    {
                        limb = info.limb,
                        times = 1f
                    }, out var _, out var _);
                }
                else if (info.player != null)
                {
                    DamageTool.damagePlayer(new DamagePlayerParameters(info.player)
                    {
                        cause = EDeathCause.SPARK,
                        killer = player.channel.owner.playerID.steamID,
                        direction = direction,
                        damage = config.SparkPlayerDamage,
                        limb = info.limb
                    }, out var _);
                }
                else if (info.animal != null)
                {
                    DamageTool.damageAnimal(new DamageAnimalParameters(info.animal, direction, config.SparkZombieDamage)
                    {
                        limb = info.limb
                    }, out var _, out var _);
                }
            }
            else
            {
                target = ray.origin + ray.direction * 60f;
                hitNormal = -ray.direction;
            }

            // 1. Lightning Bolt Beam from player's hand/aim
            EffectAsset beamAsset = Zombie_4_Ref.Find();
            if (beamAsset != null)
            {
                TriggerEffectParameters beamParams = new TriggerEffectParameters(beamAsset)
                {
                    position = origin,
                    relevantDistance = EffectManager.LARGE,
                    reliable = true
                };
                beamParams.SetDirection(direction);
                EffectManager.triggerEffect(beamParams);
            }

            // 2. Electric Impact at hit location
            EffectAsset impactAsset = Zombie_6_Ref.Find();
            if (impactAsset != null)
            {
                TriggerEffectParameters impactParams = new TriggerEffectParameters(impactAsset)
                {
                    position = target,
                    relevantDistance = EffectManager.LARGE,
                    reliable = true
                };
                impactParams.SetDirection(hitNormal);
                EffectManager.triggerEffect(impactParams);
            }

            // 3. Electrical damage with self-damage protection
            DamageHelper.ExplodeSafe(
                target,
                config.SparkRadius,
                EDeathCause.SPARK,
                player,
                config.SparkPlayerDamage,
                config.SparkZombieDamage,
                config.SparkZombieDamage * 0.7f,
                config.SparkBarricadeDamage,
                config.SparkBarricadeDamage,
                config.SparkVehicleDamage,
                50f,
                50f,
                EExplosionDamageType.ZOMBIE_ELECTRIC,
                32f,
                playImpactEffect: true,
                penetrateBuildables: false,
                EDamageOrigin.Zombie_Electric_Shock);
        }

        private void ExecuteStomp(Player player, MegaPunchConfiguration config)
        {
            Vector3 center = player.transform.position;

            // Shockwave damage centered on player with self-damage protection
            DamageHelper.ExplodeSafe(
                center + Vector3.up * 1f,
                config.StompRadius,
                EDeathCause.BOULDER,
                player,
                config.StompPlayerDamage,
                config.StompZombieDamage,
                config.StompZombieDamage * 0.7f,
                config.StompBarricadeDamage,
                config.StompBarricadeDamage,
                config.StompVehicleDamage,
                150f,
                150f,
                EExplosionDamageType.ZOMBIE_ACID,
                32f,
                playImpactEffect: true,
                penetrateBuildables: false,
                EDamageOrigin.Zombie_Stomp);

            EffectAsset shockwave = Zombie_5_Ref.Find() ?? Boulder.Metal_2_Ref.Find();
            if (shockwave != null)
            {
                EffectManager.triggerEffect(new TriggerEffectParameters(shockwave)
                {
                    position = center,
                    relevantDistance = EffectManager.LARGE,
                    reliable = true
                });
            }

            if (TryGetAliveZombie(player, out byte bound, out ushort id))
            {
                s_SendZombieStomp?.Invoke(
                    ENetReliability.Unreliable,
                    Provider.GatherRemoteClientConnections(),
                    bound,
                    id);
            }
        }

        private bool TryGetAliveZombie(Player player, out byte bound, out ushort id)
        {
            bound = 0;
            id = 0;

            if (ZombieManager.regions == null || ZombieManager.regions.Length == 0)
            {
                return false;
            }

            // 1. If player is inside a valid region and has an alive zombie there
            if (player != null && player.movement != null && player.movement.bound < ZombieManager.regions.Length)
            {
                byte pb = player.movement.bound;
                var pRegion = ZombieManager.regions[pb];
                if (pRegion != null && pRegion.zombies != null)
                {
                    for (ushort i = 0; i < pRegion.zombies.Count; i++)
                    {
                        var z = pRegion.zombies[i];
                        if (z != null && !z.isDead)
                        {
                            bound = pb;
                            id = i;
                            EnsureRegionNetworkedToClients(pb);
                            return true;
                        }
                    }
                }
            }

            // 2. Search all regions for any alive zombie
            for (byte b = 0; b < ZombieManager.regions.Length; b++)
            {
                var region = ZombieManager.regions[b];
                if (region != null && region.zombies != null)
                {
                    for (ushort i = 0; i < region.zombies.Count; i++)
                    {
                        var z = region.zombies[i];
                        if (z != null && !z.isDead)
                        {
                            bound = b;
                            id = i;
                            EnsureRegionNetworkedToClients(b);
                            return true;
                        }
                    }
                }
            }

            // 3. Fallback: if all zombies are dead, revive zombie 0 of region 0
            if (ZombieManager.regions.Length > 0 && ZombieManager.regions[0].zombies != null && ZombieManager.regions[0].zombies.Count > 0)
            {
                var z = ZombieManager.regions[0].zombies[0];
                if (z != null)
                {
                    z.isDead = false;
                    ZombieManager.sendZombieAlive(
                        z,
                        z.type,
                        (byte)z.speciality,
                        z.shirt,
                        z.pants,
                        z.hat,
                        z.gear,
                        z.transform.position,
                        MeasurementTool.angleToByte(z.transform.eulerAngles.y));

                    bound = 0;
                    id = 0;
                    EnsureRegionNetworkedToClients(0);
                    return true;
                }
            }

            return false;
        }

        private void EnsureRegionNetworkedToClients(byte bound)
        {
            if (ZombieManager.manager == null || Provider.clients == null)
            {
                return;
            }

            foreach (var client in Provider.clients)
            {
                if (client == null || client.player == null || client.player.movement == null)
                {
                    continue;
                }

                var loadedBounds = client.player.movement.loadedBounds;
                if (loadedBounds != null && bound < loadedBounds.Length)
                {
                    if (!loadedBounds[bound].isZombiesLoaded)
                    {
                        ZombieManager.manager.SendZombiesToPlayer(client.transportConnection, bound);
                        loadedBounds[bound].isZombiesLoaded = true;
                    }
                }
            }
        }
    }
}
