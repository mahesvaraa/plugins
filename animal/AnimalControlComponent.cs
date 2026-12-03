#nullable enable
using System;
using System.Reflection;
using SDG.Unturned;
using UnityEngine;

namespace AnimalControl
{
    public class AnimalControlComponent : MonoBehaviour
    {
        private static readonly FieldInfo? s_TargetField = typeof(Animal).GetField("<target>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo? s_IsWanderingField = typeof(Animal).GetField("isWandering", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo? s_IsHuntingField = typeof(Animal).GetField("<isHunting>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo? s_IsFleeingField = typeof(Animal).GetField("_isFleeing", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo? s_IsTickingField = typeof(Animal).GetField("isTicking", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo? s_IsMovingField = typeof(Animal).GetField("isMoving", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo? s_IsRunningField = typeof(Animal).GetField("isRunning", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo? s_IsStuckField = typeof(Animal).GetField("isStuck", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo? s_PendingPrimaryAttackField = typeof(PlayerInput).GetField("pendingPrimaryAttackInput", BindingFlags.Instance | BindingFlags.NonPublic);

        private Player? m_Player;
        private Animal? m_Animal;
        private CharacterController? m_Controller;
        private bool m_IsActive;
        private float m_NextAttackTime;

        private Vector3 m_OriginalPosition;
        private float m_OriginalYaw;
        private float m_SpeedMultiplier = 1.0f;
        private float m_ForwardDistance = 2.4f;
        private float m_LeadCompensation = 0.18f;

        private Vector3 m_LastPlayerPos;
        private Vector3 m_PlayerVelocity;

        public Player? ControlledBy => m_Player;
        public Animal? TargetAnimal => m_Animal;

        public void Initialize(Player player, Animal animal, float speedMultiplier, float forwardDistance, float leadCompensation)
        {
            m_Player = player;
            m_Animal = animal;
            m_SpeedMultiplier = speedMultiplier;
            m_ForwardDistance = forwardDistance;
            m_LeadCompensation = leadCompensation;
            m_Controller = animal.GetComponent<CharacterController>();

            // Save player's original location to return to later
            m_OriginalPosition = player.transform.position;
            m_OriginalYaw = player.look.yaw;
            m_LastPlayerPos = player.transform.position;
            m_PlayerVelocity = Vector3.zero;

            // Disable animal CharacterController so Unity physics does not resist manual position updates
            if (m_Controller != null)
            {
                m_Controller.enabled = false;
            }

            // Ignore collision between player and animal so player never bumps into or gets blocked by the animal
            SetCollisionIgnored(player, animal, true);

            // Set player speed multiplier from config
            m_Player.movement.sendPluginSpeedMultiplier(m_SpeedMultiplier);
            m_Player.movement.sendPluginJumpMultiplier(1.05f);

            // De-equip held item so punches trigger on LMB
            m_Player.equipment.dequip();

            // Godmode: intercept and cancel incoming player damage
            DamageTool.damagePlayerRequested += OnDamagePlayerRequested;

            // Intercept player punches (LMB)
            PlayerEquipment.OnPunch_Global += OnPlayerPunch;

            // Detach animal from pack so pack logic doesn't re-target it
            if (m_Animal.pack != null)
            {
                m_Animal.pack.animals.Remove(m_Animal);
            }

            // Silence vanilla AI completely
            SilenceVanillaAI();

            m_Animal.enabled = false;
            m_IsActive = true;

            // Initial positioning ahead of player
            UpdateAnimalPosition();
        }

        private static void SetCollisionIgnored(Player player, Animal animal, bool ignore)
        {
            if (player == null || animal == null) return;

            var playerColliders = player.GetComponentsInChildren<Collider>();
            var animalColliders = animal.GetComponentsInChildren<Collider>();

            foreach (var pCol in playerColliders)
            {
                if (pCol == null) continue;
                foreach (var aCol in animalColliders)
                {
                    if (aCol == null) continue;
                    Physics.IgnoreCollision(pCol, aCol, ignore);
                }
            }
        }

        private void OnDamagePlayerRequested(ref DamagePlayerParameters parameters, ref bool shouldAllow)
        {
            if (m_IsActive && m_Player != null && parameters.player == m_Player)
            {
                shouldAllow = false;
                parameters.damage = 0f;
            }
        }

        private void OnPlayerPunch(PlayerEquipment eq, EPlayerPunch punch)
        {
            if (m_IsActive && eq != null && eq.player == m_Player)
            {
                TryPerformAttack();
            }
        }

        public void TryPerformAttack()
        {
            if (m_Animal == null || m_Animal.isDead || m_Player == null)
                return;

            if (Time.time < m_NextAttackTime)
                return;

            m_NextAttackTime = Time.time + 0.6f;

            // 1. Play animal attack animation across network
            AnimalManager.sendAnimalAttack(m_Animal);

            // 2. Damage targets in radius & forward cone
            Vector3 originPos = m_Animal.transform.position;
            Vector3 forward = m_Animal.transform.forward;
            float damage = (m_Animal.asset != null && m_Animal.asset.damage > 0) ? (float)m_Animal.asset.damage : 40f;
            if (damage < 30f) damage = 40f;

            float maxRangeSq = 16f; // 4 meters max

            // Damage Zombies
            if (ZombieManager.regions != null)
            {
                for (byte b = 0; b < ZombieManager.regions.Length; b++)
                {
                    var region = ZombieManager.regions[b];
                    if (region?.zombies == null) continue;

                    for (int z = 0; z < region.zombies.Count; z++)
                    {
                        var zombie = region.zombies[z];
                        if (zombie == null || zombie.isDead) continue;

                        Vector3 diff = zombie.transform.position - originPos;
                        float distSq = diff.sqrMagnitude;
                        if (distSq <= maxRangeSq)
                        {
                            if (distSq < 4f || Vector3.Dot(forward, diff.normalized) > 0.1f)
                            {
                                DamageZombieParameters p = new DamageZombieParameters(zombie, forward, damage)
                                {
                                    instigator = m_Player,
                                    times = 1f,
                                    limb = ELimb.SPINE,
                                    respectArmor = false
                                };
                                DamageTool.damageZombie(p, out _, out _);
                            }
                        }
                    }
                }
            }

            // Damage Players
            if (Provider.clients != null)
            {
                for (int i = 0; i < Provider.clients.Count; i++)
                {
                    var client = Provider.clients[i];
                    if (client == null || client.player == null) continue;
                    var victim = client.player;
                    if (victim == m_Player || victim.life.isDead) continue;

                    Vector3 diff = victim.transform.position - originPos;
                    float distSq = diff.sqrMagnitude;
                    if (distSq <= maxRangeSq)
                    {
                        if (distSq < 4f || Vector3.Dot(forward, diff.normalized) > 0.1f)
                        {
                            DamagePlayerParameters p = new DamagePlayerParameters(victim)
                            {
                                cause = EDeathCause.ANIMAL,
                                killer = m_Player.channel.owner.playerID.steamID,
                                direction = forward,
                                damage = damage,
                                times = 1f,
                                limb = ELimb.SPINE,
                                respectArmor = true
                            };
                            DamageTool.damagePlayer(p, out _);
                        }
                    }
                }
            }

            // Damage other Animals
            if (AnimalManager.animals != null)
            {
                for (int a = 0; a < AnimalManager.animals.Count; a++)
                {
                    var otherAnimal = AnimalManager.animals[a];
                    if (otherAnimal == null || otherAnimal == m_Animal || otherAnimal.isDead) continue;

                    Vector3 diff = otherAnimal.transform.position - originPos;
                    float distSq = diff.sqrMagnitude;
                    if (distSq <= maxRangeSq)
                    {
                        if (distSq < 4f || Vector3.Dot(forward, diff.normalized) > 0.1f)
                        {
                            DamageAnimalParameters p = new DamageAnimalParameters(otherAnimal, forward, damage)
                            {
                                instigator = m_Player,
                                times = 1f,
                                limb = ELimb.SPINE
                            };
                            DamageTool.damageAnimal(p, out _, out _);
                        }
                    }
                }
            }

            // Damage Barricades
            Collider[] overlaps = Physics.OverlapSphere(originPos + forward * 1.5f, 2.5f, RayMasks.DAMAGE_SERVER);
            foreach (var col in overlaps)
            {
                if (col == null || col.transform.root == m_Animal.transform || col.transform.root == m_Player.transform) continue;
                if (col.transform.CompareTag("Barricade"))
                {
                    BarricadeManager.damage(col.transform, damage, 1f, false, m_Player.channel.owner.playerID.steamID, EDamageOrigin.Animal_Attack);
                }
            }
        }

        private void SilenceVanillaAI()
        {
            if (m_Animal == null) return;

            s_IsWanderingField?.SetValue(m_Animal, false);
            s_IsHuntingField?.SetValue(m_Animal, false);
            s_IsFleeingField?.SetValue(m_Animal, false);
            s_IsTickingField?.SetValue(m_Animal, false);
            s_IsMovingField?.SetValue(m_Animal, false);
            s_IsRunningField?.SetValue(m_Animal, false);
            s_IsStuckField?.SetValue(m_Animal, false);
            s_TargetField?.SetValue(m_Animal, m_Animal.transform.position);

            if (AnimalManager.tickingAnimals != null && AnimalManager.tickingAnimals.Contains(m_Animal))
            {
                AnimalManager.tickingAnimals.Remove(m_Animal);
            }
        }

        private void UpdateAnimalPosition()
        {
            if (m_Player == null || m_Animal == null) return;

            // Unturned snapshot buffer latency = ping + UPDATE_DELAY (0.12s) + UPDATE_TIME (0.10s)
            float ping = (m_Player.channel?.owner != null) ? Mathf.Max(0.01f, m_Player.channel.owner.ping) : 0.04f;
            float autoLead = ping + 0.22f;
            float effectiveLead = (m_LeadCompensation > 0.01f) ? m_LeadCompensation : autoLead;

            // Lead offset: advances the animal forward proportionally to speed & latency
            // so that after network buffer delay, the animal stays exactly m_ForwardDistance ahead
            Vector3 leadOffset = m_PlayerVelocity * effectiveLead;

            Vector3 targetPos = m_Player.transform.position + m_Player.transform.forward * m_ForwardDistance + leadOffset;

            // Prevent clipping through walls / obstacles in front, explicitly ignoring the animal and player
            Vector3 rayStart = m_Player.transform.position + Vector3.up * 0.5f;
            Vector3 toTarget = targetPos - m_Player.transform.position;
            float targetDist = toTarget.magnitude;
            if (targetDist > 0.1f)
            {
                Vector3 dir = toTarget / targetDist;
                RaycastHit[] hits = Physics.SphereCastAll(rayStart, 0.35f, dir, targetDist, RayMasks.BLOCK_COLLISION);
                for (int i = 0; i < hits.Length; i++)
                {
                    var hit = hits[i];
                    if (hit.transform == null) continue;
                    Transform root = hit.transform.root;
                    if (root == m_Animal.transform || root == m_Player.transform) continue;

                    targetPos = rayStart + dir * Mathf.Max(0.5f, hit.distance - 0.2f);
                    break;
                }
            }

            // Snap cleanly to ground height
            if (Physics.Raycast(targetPos + Vector3.up * 2f, Vector3.down, out var groundHit, 4f, RayMasks.BLOCK_COLLISION))
            {
                targetPos.y = groundHit.point.y;
            }
            else
            {
                float terrainY = LevelGround.getHeight(targetPos);
                if (targetPos.y < terrainY)
                {
                    targetPos.y = terrainY;
                }
            }

            m_Animal.transform.position = targetPos;
            m_Animal.transform.rotation = Quaternion.Euler(0f, m_Player.look.yaw, 0f);

            // Signal network state update so AnimalManager broadcasts to all clients
            m_Animal.isUpdated = true;
        }

        private void Update()
        {
            if (!m_IsActive || m_Player == null || m_Animal == null)
                return;

            // Keep animal position fresh right before AnimalManager.Update sends states
            UpdateAnimalPosition();
        }

        private void FixedUpdate()
        {
            if (!m_IsActive || m_Player == null || m_Animal == null)
            {
                Destroy(this);
                return;
            }

            // Check if player or animal is dead / disconnected
            if (m_Player.life.isDead || m_Animal.isDead || m_Animal.gameObject == null)
            {
                StopControl();
                return;
            }

            // Continuously prevent vanilla tick
            SilenceVanillaAI();

            // Compute player velocity smoothly in physics tick (FixedUpdate only)
            // to prevent zero-delta sampling and backward stumbling
            if (Time.fixedDeltaTime > 0.0001f)
            {
                Vector3 delta = m_Player.transform.position - m_LastPlayerPos;
                Vector3 instantVelocity = delta / Time.fixedDeltaTime;
                m_PlayerVelocity = Vector3.Lerp(m_PlayerVelocity, instantVelocity, 0.35f);
                m_LastPlayerPos = m_Player.transform.position;
            }

            // Godmode: keep player full health and unlimited stamina
            m_Player.life.serverModifyHealth(100f);
            m_Player.life.serverModifyStamina(100f);
            m_Player.life.serverModifyFood(100f);
            m_Player.life.serverModifyWater(100f);
            m_Player.life.serverModifyVirus(100f);
            m_Player.life.serverSetBleeding(false);
            m_Player.life.serverSetLegsBroken(false);

            // Synchronize animal position slightly ahead of the player
            UpdateAnimalPosition();

            // Attack input from network packet (LMB)
            if (s_PendingPrimaryAttackField != null)
            {
                var attackFlags = (EAttackInputFlags)(s_PendingPrimaryAttackField.GetValue(m_Player.input) ?? EAttackInputFlags.None);
                if (attackFlags.HasFlag(EAttackInputFlags.Start) || attackFlags != EAttackInputFlags.None)
                {
                    TryPerformAttack();
                }
            }

            // Attack input from Spacebar
            if (m_Player.input.keys != null && m_Player.input.keys.Length > 0 && m_Player.input.keys[0])
            {
                TryPerformAttack();
            }
        }

        public void StopControl()
        {
            if (!m_IsActive)
                return;

            m_IsActive = false;

            // Remove Godmode & Punch listeners
            DamageTool.damagePlayerRequested -= OnDamagePlayerRequested;
            PlayerEquipment.OnPunch_Global -= OnPlayerPunch;

            // Restore player movement & teleport back to origin
            if (m_Player != null && m_Player.movement != null)
            {
                m_Player.movement.sendPluginSpeedMultiplier(1f);
                m_Player.movement.sendPluginJumpMultiplier(1f);

                // Teleport player back to the spot where they started control
                m_Player.teleportToLocationUnsafe(m_OriginalPosition, m_OriginalYaw);
            }

            // Restore collisions between player and animal
            if (m_Player != null && m_Animal != null)
            {
                SetCollisionIgnored(m_Player, m_Animal, false);
            }

            // Re-enable CharacterController and restore vanilla state
            if (m_Controller != null)
            {
                m_Controller.enabled = true;
            }

            // Mark dead so clients hide the animal cleanly
            // DO NOT call Destroy or remove from AnimalManager.animals to avoid index desync!
            if (m_Animal != null && !m_Animal.isDead)
            {
                AnimalManager.sendAnimalDead(m_Animal, Vector3.up, ERagdollEffect.NONE);
            }

            Destroy(this);
        }

        private void OnDestroy()
        {
            if (m_IsActive)
            {
                StopControl();
            }
        }
    }
}
