using System;
using SDG.Unturned;
using Steamworks;
using UnityEngine;

namespace GrenadierZombies
{
    public class GrenadierProjectile : MonoBehaviour
    {
        public Zombie Thrower;
        public GrenadeType Type;
        public Vector3 Velocity;
        public float FuseSeconds = 2.0f;
        public ushort ExplosionEffectId = 45;
        public float ExplosionRadius = 7.0f;
        public float PlayerDamage = 65.0f;
        public float ZombieDamage = 150.0f;
        public float BarricadeDamage = 250.0f;
        public float VehicleDamage = 200.0f;

        public bool Exploded { get; private set; }

        private float m_SpawnTime;

        private void Awake()
        {
            m_SpawnTime = Time.time;
        }

        private void FixedUpdate()
        {
            if (Exploded)
            {
                return;
            }

            // Timed fuse check
            if (Type == GrenadeType.Frag && Time.time - m_SpawnTime >= FuseSeconds)
            {
                Explode();
                return;
            }

            // Apply gravity for ballistic arc (like AirStrike RocketController)
            Velocity += Physics.gravity * Time.fixedDeltaTime;

            float step = Velocity.magnitude * Time.fixedDeltaTime;

            if (step > 0.001f)
            {
                // Raycast ahead for collision
                Ray ray = new Ray(transform.position, Velocity.normalized);
                if (Physics.Raycast(ray, out RaycastHit hit, step + 0.15f, RayMasks.DAMAGE_SERVER | RayMasks.BLOCK_COLLISION))
                {
                    // Never collide with the zombie who threw the grenade
                    if (Thrower != null && (hit.collider.transform == Thrower.transform || hit.collider.transform.IsChildOf(Thrower.transform)))
                    {
                        // Pass through thrower
                    }
                    else
                    {
                        // Impact grenade or direct hit on a player explodes immediately
                        if (Type == GrenadeType.Impact || hit.collider.CompareTag("Player") || hit.collider.CompareTag("Agent"))
                        {
                            transform.position = hit.point;
                            Explode();
                            return;
                        }

                        // Frag grenade bounces off surfaces
                        transform.position = hit.point + hit.normal * 0.15f;
                        Velocity = Vector3.Reflect(Velocity, hit.normal) * 0.45f;

                        if (Velocity.magnitude < 1.0f)
                        {
                            Velocity = Vector3.zero;
                        }
                        return;
                    }
                }
            }

            transform.position += Velocity * Time.fixedDeltaTime;
            if (Velocity.sqrMagnitude > 0.01f)
            {
                transform.rotation = Quaternion.LookRotation(Velocity);
            }
        }

        public void Explode()
        {
            if (Exploded)
            {
                return;
            }

            Exploded = true;
            Vector3 pos = transform.position;

            if (Provider.isServer)
            {
                try
                {
                    // 1. Play Explosion Effect (ID 45 = Bomb_2 / RPG explosion, fallback 34 = Bomb_1)
                    EffectAsset explosionAsset = Assets.find(EAssetType.EFFECT, ExplosionEffectId) as EffectAsset
                                              ?? Assets.find(EAssetType.EFFECT, 45) as EffectAsset
                                              ?? Assets.find(EAssetType.EFFECT, 34) as EffectAsset;

                    if (explosionAsset != null)
                    {
                        TriggerEffectParameters effectParams = new TriggerEffectParameters(explosionAsset)
                        {
                            position = pos,
                            relevantDistance = EffectManager.LARGE,
                            reliable = true
                        };
                        EffectManager.triggerEffect(effectParams);
                    }

                    // 2. Grenade explosion damage
                    DamageTool.explode(
                        pos,
                        ExplosionRadius,
                        EDeathCause.GRENADE,
                        CSteamID.Nil,
                        PlayerDamage,
                        ZombieDamage,
                        ZombieDamage * 0.7f,
                        BarricadeDamage,
                        BarricadeDamage,
                        VehicleDamage,
                        150f,
                        150f,
                        out var _,
                        EExplosionDamageType.CONVENTIONAL,
                        alertRadius: 32f,
                        playImpactEffect: true,
                        penetrateBuildables: false,
                        EDamageOrigin.Unknown);
                }
                catch (Exception ex)
                {
                    UnturnedLog.exception(ex, "[GrenadierZombies] Exception during Explode:");
                }
            }

            Destroy(gameObject, 0.05f);
        }
    }
}
