using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Extensions.Logging;
using AdvancedAIBots.Models;
using AdvancedAIBots.Services;
using SDG.Unturned;
using SDG.NetTransport;
using UnityEngine.Events;
using UnityEngine;
using Pathfinding;
using Cysharp.Threading.Tasks;
using Steamworks;
using System.Reflection;
using AdvancedAIBots.Components.States;

namespace AdvancedAIBots.Components
{
    public class AIBotComponent : MonoBehaviour
    {
        private IAIBotState? m_CurrentState;
        
        public UnityAction? OnDestroyAction { get; set; }

        private void OnDestroy()
        {
            if (m_Player?.life != null) m_Player.life.onLifeUpdated -= OnLifeUpdated;
            if (m_Seeker != null) Destroy(m_Seeker);
            
            OnDestroyAction?.Invoke();
            
            m_Logger?.LogInformation($"Bot {m_Player?.name} AIBotComponent destroyed and events unsubscribed.");
        }

        public void ChangeState(IAIBotState newState)
        {
            m_CurrentState?.Exit(this);
            m_CurrentState = newState;
            m_CurrentState.Enter(this);
        }

        // Expose fields needed by states
        public Player Player => m_Player;
        public BotProfile Profile => m_Profile;
        public AIBotConfiguration Config => m_Config;
        public Microsoft.Extensions.Logging.ILogger Logger => m_Logger;
        public void TryHealWrapper() => TryHeal();
        public void ApplyEvasiveMovementWrapper() => ApplyEvasiveMovement();
        public void HandleCombatWrapper() => HandleCombat();
        public bool IsOutOfAmmoWrapper() => IsOutOfAmmo();
        public void NavigateToPath(Vector3 pos) => NavigateTo(pos);
        public void ClearPath() { m_Path = null; m_MoveDirection = Vector3.zero; }
        public void StopMovement() { if (m_VelocityField != null) m_VelocityField.SetValue(m_Player.movement, Vector3.zero); }
        public bool IsHealingRequired() => m_Player.life.health < 100f * Profile.Healing.HealthThreshold;
        public bool CanHeal() => true;
        public bool IsHealing => m_IsHealing;
        public bool IsCrouching { get; set; } = false;
        
        public bool IsSprinting { get => m_IsSprinting; set => m_IsSprinting = value; }
        public float TargetYaw { get => m_TargetYaw; set => m_TargetYaw = value; }
        public float TargetPitch { get => m_TargetPitch; set => m_TargetPitch = value; }
        public bool IsTargetingZombie { get => m_IsTargetingZombie; set => m_IsTargetingZombie = value; }
        public bool HasTargetInSight => m_HasTargetInSight;
        public bool IsUsingMeleeFallback => m_IsUsingMeleeFallback;
        public bool IsReloading => m_IsReloading;
        public Zombie? TargetZombie { get => m_TargetZombie; set => m_TargetZombie = value; }
        public string SpawnZoneId { get; set; } = string.Empty;
        public Vector3 MoveDirection { get => m_MoveDirection; set => m_MoveDirection = value; }
        public Player? Target { get => m_Target; set => m_Target = value; }

        private Player m_Player = null!;
        private BotProfile m_Profile = null!;
        private IAIBotManager m_Manager = null!;
        private AIBotConfiguration m_Config = null!;
        private Microsoft.Extensions.Logging.ILogger m_Logger = null!;
        private Player? m_Target;
        private Zombie? m_TargetZombie;
        private bool m_IsTargetingZombie;
        
        private float m_Yaw;
        private float m_Pitch;
        private float m_TargetYaw;
        private float m_TargetPitch;
        private uint m_SimulationFrame;
        
        private static FieldInfo? m_VelocityField;
        private static FieldInfo? s_UseableMelee_SendPlaySwing;
        private static FieldInfo? s_UseableGun_SendPlayShoot;
        private static FieldInfo? s_UseableConsumeable_SendPlayConsume;
        private static MethodInfo? s_UseableMelee_InvokeMethod;
        private static MethodInfo? s_UseableGun_InvokeMethod;
        private static MethodInfo? s_UseableConsumeable_InvokeMethod;
        private static MethodInfo? s_UseableMelee_SwingMethod;
        private static MethodInfo? s_UseableGun_FireMethod;
        private static MethodInfo? s_UseableConsumeable_ConsumeMethod;
        private static MethodInfo? s_DamageTool_ServerSpawnBulletImpact;
        private static MethodInfo? s_DamageTool_GetBarricadeRoot;
        private static MethodInfo? s_DamageTool_GetStructureRoot;
        private static MethodInfo? s_DamageTool_GetResourceRoot;
        
        private const float PATH_UPDATE_INTERVAL = 0.25f; // Чаще обновляем путь
        private const float JUMP_COOLDOWN = 1.0f;

        private Vector3 m_MoveDirection;
        private Vector3 m_LookDirection;
        private bool m_IsSprinting;
        private int m_JumpFrames = 0;
        private float m_LastJumpTime;
        private Vector3 m_LastPosition;
        private float m_StuckDuration;
        private EAttackInputFlags m_PrimaryAttack;
        private List<PlayerInputPacket.ClientRaycast> m_PendingInputs = new List<PlayerInputPacket.ClientRaycast>();
        private bool m_ShouldShootNextTick;
        private float m_NextFireTime;
        private bool m_IsReloading;
        private float m_ReloadFinishedTime;
        private bool m_IsHealing;
        private float m_HealingFinishedTime;
        private float m_HealingStrafeTimer;
        private int m_HealingStrafeDirection = 1;
        private bool m_IsEquipping;
        private float m_EquipFinishedTime;
        private float m_ReactionFinishedTime;
        private int m_ShotsFired;
        private int m_MeleeAttackTicks;
        private bool m_IsUsingMeleeFallback;
        private bool m_HasTargetInSight;

        private Seeker m_Seeker = null!;
        private Path? m_Path;
        private int m_CurrentPathIndex;
        private float m_NextPathUpdateTime;

        public void Initialize(Player player, BotProfile profile, IAIBotManager manager, Microsoft.Extensions.Logging.ILogger logger, AIBotConfiguration config)
        {
            m_Player = player;
            m_Profile = profile;
            m_Manager = manager;
            m_Logger = logger;
            m_Config = config;
            
            if (m_Config.DebugLogging)
                m_Logger.LogInformation($"Initializing bot {m_Player.name} with profile {profile.Id}. ZombieDefense: {profile.EnableZombieDefense}");
            
            m_Yaw = transform.rotation.eulerAngles.y;
            m_Pitch = 90f;
            m_TargetYaw = m_Yaw;
            m_TargetPitch = m_Pitch;
            m_NextFireTime = 0f;
            m_EquipFinishedTime = 0f;
            m_IsReloading = false;
            
            m_Seeker = gameObject.AddComponent<Seeker>();

            if (m_VelocityField == null)
            {
                m_VelocityField = typeof(PlayerMovement).GetField("velocity", BindingFlags.Instance | BindingFlags.NonPublic);
            }

            if (s_UseableMelee_SendPlaySwing == null)
            {
                s_UseableMelee_SendPlaySwing = typeof(UseableMelee).GetField("SendPlaySwing", BindingFlags.Static | BindingFlags.NonPublic);
                if (s_UseableMelee_SendPlaySwing != null)
                {
                    var sendPlaySwing = s_UseableMelee_SendPlaySwing.GetValue(null);
                    if (sendPlaySwing != null)
                    {
                        // Explicitly specify parameter types to avoid AmbiguousMatchException
                        s_UseableMelee_InvokeMethod = sendPlaySwing.GetType().GetMethod("Invoke", new Type[] { 
                            typeof(NetId), 
                            typeof(ENetReliability), 
                            typeof(List<ITransportConnection>), 
                            typeof(ESwingMode) 
                        });
                    }
                }
            }

            if (s_UseableGun_SendPlayShoot == null)
            {
                s_UseableGun_SendPlayShoot = typeof(UseableGun).GetField("SendPlayShoot", BindingFlags.Static | BindingFlags.NonPublic);
                if (s_UseableGun_SendPlayShoot != null)
                {
                    var sendPlayShoot = s_UseableGun_SendPlayShoot.GetValue(null);
                    if (sendPlayShoot != null)
                    {
                        // Explicitly specify parameter types to avoid AmbiguousMatchException
                        s_UseableGun_InvokeMethod = sendPlayShoot.GetType().GetMethod("Invoke", new Type[] { 
                            typeof(NetId), 
                            typeof(ENetReliability), 
                            typeof(List<ITransportConnection>) 
                        });
                    }
                }
            }

            if (s_UseableConsumeable_SendPlayConsume == null)
            {
                s_UseableConsumeable_SendPlayConsume = typeof(UseableConsumeable).GetField("SendPlayConsume", BindingFlags.Static | BindingFlags.NonPublic);
                if (s_UseableConsumeable_SendPlayConsume != null)
                {
                    var sendPlayConsume = s_UseableConsumeable_SendPlayConsume.GetValue(null);
                    if (sendPlayConsume != null)
                    {
                        s_UseableConsumeable_InvokeMethod = sendPlayConsume.GetType().GetMethod("Invoke", new Type[] {
                            typeof(NetId),
                            typeof(ENetReliability),
                            typeof(List<ITransportConnection>),
                            typeof(EConsumeMode)
                        });
                    }
                }
            }

            if (s_UseableMelee_SwingMethod == null)
                s_UseableMelee_SwingMethod = typeof(UseableMelee).GetMethod("swing", BindingFlags.Instance | BindingFlags.NonPublic);
            
            if (s_UseableGun_FireMethod == null)
                s_UseableGun_FireMethod = typeof(UseableGun).GetMethod("fire", BindingFlags.Instance | BindingFlags.NonPublic);

            if (s_UseableConsumeable_ConsumeMethod == null)
                s_UseableConsumeable_ConsumeMethod = typeof(UseableConsumeable).GetMethod("consume", BindingFlags.Instance | BindingFlags.NonPublic);

            if (s_DamageTool_ServerSpawnBulletImpact == null)
                s_DamageTool_ServerSpawnBulletImpact = typeof(DamageTool).GetMethod("ServerSpawnBulletImpact", BindingFlags.Static | BindingFlags.NonPublic, null, new Type[] { typeof(Vector3), typeof(Vector3), typeof(string), typeof(Transform), typeof(SteamPlayer), typeof(List<ITransportConnection>) }, null);

            if (s_DamageTool_GetBarricadeRoot == null)
                s_DamageTool_GetBarricadeRoot = typeof(DamageTool).GetMethod("getBarricadeRootTransform", BindingFlags.Static | BindingFlags.NonPublic);
            
            if (s_DamageTool_GetStructureRoot == null)
                s_DamageTool_GetStructureRoot = typeof(DamageTool).GetMethod("getStructureRootTransform", BindingFlags.Static | BindingFlags.NonPublic);

            if (s_DamageTool_GetResourceRoot == null)
                s_DamageTool_GetResourceRoot = typeof(DamageTool).GetMethod("getResourceRootTransform", BindingFlags.Static | BindingFlags.NonPublic);

            // Life events
            if (m_Player.life != null)
            {
                m_Player.life.onLifeUpdated += OnLifeUpdated;
            }

            // Ensure character controller is active and rigidbody is gone
            // This is CRITICAL for smooth stepping over obstacles because Unity's CharacterController handles stepOffset automatically!
            if (m_Player.movement != null && m_Player.movement.controller != null)
            {
                m_Player.movement.controller.enabled = true;
            }

            if (m_Player.transform.TryGetComponent<Rigidbody>(out var rigidbody))
            {
                UnityEngine.Object.Destroy(rigidbody);
            }

            // Recommended: Initialize input simulation state via reflection
            var input = m_Player.input;
            if (input != null)
            {
                var tickField = typeof(PlayerInput).GetField("_tick", BindingFlags.Instance | BindingFlags.NonPublic);
                if (tickField != null) tickField.SetValue(input, Time.realtimeSinceStartup);
                
                var simulationField = typeof(PlayerInput).GetField("_simulation", BindingFlags.Instance | BindingFlags.NonPublic);
                if (simulationField != null) simulationField.SetValue(input, 1u);

                var lastInputedField = typeof(PlayerInput).GetField("lastInputed", BindingFlags.Instance | BindingFlags.NonPublic);
                if (lastInputedField != null) lastInputedField.SetValue(input, Time.realtimeSinceStartup);

                var hasInputedField = typeof(PlayerInput).GetField("hasInputed", BindingFlags.Instance | BindingFlags.NonPublic);
                if (hasInputedField != null) hasInputedField.SetValue(input, true);

                var inputsField = typeof(PlayerInput).GetField("inputs", BindingFlags.Instance | BindingFlags.NonPublic);
                if (inputsField != null && inputsField.GetValue(input) == null)
                {
                    inputsField.SetValue(input, new Queue<InputInfo>());
                }
            }

            if (m_Player.channel.owner != null)
            {
                m_Player.channel.owner.timeLastPacketWasReceivedFromClient = Time.realtimeSinceStartup;
            }

            if (m_Player.movement != null)
            {
                m_Player.movement.canAddSimulationResultsToUpdates = true;
            }

            // Appearance
            SyncAppearance();

            // The bot already has its own colliders from being a Player (hitboxes on layer 10).
            // Adding an extra PhysicalCollider might cause self-hit issues with raycasts.
            // AddPhysicalCollider();
            
            // Equip weapon
            EquipWeapon().Forget();

            // Setup initial state
            ChangeState(new PatrolState());
        }

        private void Update()
        {
            if (m_Player == null || m_Player.life.isDead) return;

            // Сначала проверяем зомби-угрозу (приоритет защиты)
            if (m_TargetZombie != null && (m_TargetZombie.isDead || Vector3.Distance(transform.position, m_TargetZombie.transform.position) > m_Profile.ZombieThreatRadius * 1.2f))
            {
                m_TargetZombie = null;
                m_IsTargetingZombie = false;
            }

            // Поиск игрока как основной цели
            if (m_Target == null || m_Target.life.isDead || Vector3.Distance(transform.position, m_Target.transform.position) > m_Profile.DetectionRange * 1.5f)
            {
                Player? oldTarget = m_Target;
                FindTarget();
                if (m_Target != null && m_Target != oldTarget)
                {
                    m_ReactionFinishedTime = Time.time + (m_Profile.Tactical.ReactionTimeMs / 1000.0f);
                }
            }

            // Sync look
            m_Player.look.updateLook();
        }private void FixedUpdate()
        {
            if (m_Player == null || m_Player.life == null || m_Player.life.isDead) return;

            // Prevent inactivity kick
            if (m_Player.channel != null && m_Player.channel.owner != null)
            {
                m_Player.channel.owner.timeLastPacketWasReceivedFromClient = Time.realtimeSinceStartup;
            }

            UpdateAI();

            if (m_CurrentState != null)
                m_CurrentState.Update(this);
            
            // Removed manual m_VelocityField modifications. Let CharacterController handle physics!
            // FORCE rotation using Player.look based on move direction if we're not aiming at someone
            if (m_MoveDirection.sqrMagnitude > 0.01f && m_Target == null && m_TargetZombie == null)
            {
                if (m_LookDirection == Vector3.zero) m_LookDirection = m_MoveDirection;
                // Сглаживаем вектор взгляда, чтобы голова не дергалась на каждый узел навигации
                m_LookDirection = Vector3.Lerp(m_LookDirection, m_MoveDirection, Time.fixedDeltaTime * 2.5f);
                m_TargetYaw = (Mathf.Atan2(m_LookDirection.x, m_LookDirection.z) * Mathf.Rad2Deg);
            }

            // Check for healing (Unturned players have 100 health normally) (Unturned players have 100 health normally)
            byte maxHealthValue = 100;
            if (!m_IsHealing && !m_IsReloading && m_Player.life.health < (maxHealthValue * m_Profile.Healing.HealthThreshold))
            {
                TryHeal();
            }

            m_SimulationFrame++;
            float deltaTime = Time.fixedDeltaTime;

            // ВАЖНО: Применяем алгоритм огибания препятствий независимо от состояний
            ApplyAvoidance();

            // Проверяем препятствия, если бот движется
            if (m_MoveDirection.sqrMagnitude > 0.01f)
            {
                CheckForObstacles();
            }

            // Проверка оружия каждые 2 секунды (100 тиков при 50 FPS)
            if (m_SimulationFrame % 100 == 0)
            {
                CheckEquippedWeapon();
            }

            // Handle reloading state
            if (m_IsReloading)
            {
                if (Time.time >= m_ReloadFinishedTime)
                {
                    m_IsReloading = false;
                    CompleteReload();
                }
            }

            // Handle healing state
            if (m_IsHealing)
            {
                // Allow movement but disable sprinting to look more natural while using an item
                m_IsSprinting = false;
                
                // Add some sideways movement to avoid being an easy target
                ApplyEvasiveMovement();
            }

            // Smooth rotation to avoid jerks
            m_Yaw = Mathf.MoveTowardsAngle(m_Yaw, m_TargetYaw, m_Config.RotationSpeed * 4f * deltaTime);
            m_Pitch = Mathf.MoveTowards(m_Pitch, m_TargetPitch, m_Config.RotationSpeed * 2f * deltaTime);

            // Keep m_Yaw in [0, 360] range
            m_Yaw %= 360f;
            if (m_Yaw < 0) m_Yaw += 360f;

            // Update rotation and aim
            if (m_Player != null && m_Player.look != null)
            {
                m_Player.look.simulate(m_Yaw, m_Pitch, deltaTime);
                // CRUCIAL: Unturned server might not immediately update the base transform.
                // We MUST set it so SimulateInput's transform.InverseTransformDirection works correctly!
                transform.rotation = Quaternion.Euler(0, m_Yaw, 0);
            }

            // ПРОВЕРКА ПАТРОНОВ: Если патронов нет, начинаем перезарядку сразу, не дожидаясь выстрела
            if (!m_IsReloading && !m_IsHealing && m_Player != null && m_Player.equipment != null && m_Player.equipment.asset is ItemGunAsset currentGunAsset)
            {
                if (m_Player.equipment.useable is UseableGun useableGun)
                {
                    var ammoField = typeof(UseableGun).GetField("ammo", BindingFlags.Instance | BindingFlags.NonPublic);
                    if (ammoField != null)
                    {
                        object ammoVal = ammoField.GetValue(useableGun);
                        if (ammoVal != null && (byte)ammoVal < currentGunAsset.ammoPerShot)
                        {
                            StartReload();
                        }
                    }
                }
            }
            
            // Handle shooting logic
            if (m_ShouldShootNextTick)
            {
                m_ShouldShootNextTick = false;
                if (m_Player != null && m_Player.equipment != null)
                {
                    if (m_Player.equipment.asset is ItemGunAsset currentGun)
                    {
                        // Мы уже проверили патроны выше, но на всякий случай оставим проверку здесь для безопасности
                        if (IsOutOfAmmo())
                        {
                            StartReload();
                            return;
                        }

                        PerformShootRaycast(currentGun);
                        // Force primary attack flags for tockShoot
                        m_PrimaryAttack = EAttackInputFlags.Start | EAttackInputFlags.Stop;
                    }
                    else if (m_Player.equipment.asset is ItemMeleeAsset currentMelee)
                    {
                        PerformMeleeAttack(currentMelee);
                        // Для мелишки важно зажать кнопку на несколько тиков
                        m_PrimaryAttack = EAttackInputFlags.Start;
                        m_MeleeAttackTicks = 5; // Держим 5 тиков (0.1 сек)
                    }
                }
            }
            else if (m_MeleeAttackTicks > 0)
            {
                m_MeleeAttackTicks--;
                m_PrimaryAttack = EAttackInputFlags.Start;
            }
            else
            {
                // Reset attack flags if not shooting
                m_PrimaryAttack = EAttackInputFlags.None;
            }

            // --- Stuck & Obstacle/Slope Detection ---
            if (m_MoveDirection.sqrMagnitude > 0.01f)
            {
                if (Vector3.Distance(transform.position, m_LastPosition) < 0.2f * deltaTime)
                {
                    m_StuckDuration += deltaTime;
                }
                else
                {
                    m_StuckDuration = 0f;
                }

                // 1. Force jump if stuck based on generic position change (Fallback)
                if (m_StuckDuration > 0.5f && Time.time > m_LastJumpTime + JUMP_COOLDOWN)
                {
                    Vector3 rayDir = m_MoveDirection.normalized;
                    Vector3 rayStartUpper = transform.position + Vector3.up * 1.8f;
                    if (!Physics.Raycast(rayStartUpper, rayDir, m_Config.ObstacleRayDistance, RayMasks.BLOCK_COLLISION))
                    {
                        m_JumpFrames = 10; m_LastJumpTime = Time.time;
                        m_StuckDuration = 0f;
                    }
                }
                
                // 2. Immediate Obstacle and Slope Bypass (like BaseAIBot)
                if (Time.time > m_LastJumpTime + JUMP_COOLDOWN && m_Player.movement.isGrounded)
                {
                    // Aggressive jumping for hills/slopes
                    Vector3 rayStart = transform.position + transform.forward * 0.8f + Vector3.up * 1.0f;
                    if (Physics.Raycast(rayStart, Vector3.down, out var groundHit, 2.5f, RayMasks.GROUND | RayMasks.ENVIRONMENT))
                    {
                        float slopeAngle = Vector3.Angle(Vector3.up, groundHit.normal);
                        float heightDiff = groundHit.point.y - transform.position.y;

                        if (slopeAngle > 25f || heightDiff > 0.3f)
                        {
                            m_JumpFrames = 10; 
                            m_LastJumpTime = Time.time;
                            // JUMP_COOLDOWN logic handles pacing
                        }
                    }
                    else
                    {
                        // Obstacle detection (waist height) if slope raycast didn't hit ground
                        Vector3 forward = transform.forward;
                        Vector3 obsRayStart = transform.position + Vector3.up * 1.0f;
                        if (Physics.Raycast(obsRayStart, forward, out var hit, 1.2f, RayMasks.BLOCK_COLLISION))
                        {
                            // Ensure nothing blocks the head
                            if (!Physics.Raycast(transform.position + Vector3.up * 2.5f, forward, 1.2f, RayMasks.BLOCK_COLLISION))
                            {
                                m_JumpFrames = 10;
                                m_LastJumpTime = Time.time;
                            }
                        }
                    }
                }
            }
            else
            {
                m_StuckDuration = 0f;
            }

            // Simulate inputs (raycasts)
            if (m_Player != null && m_Player.input != null)
            {
                // Ensure inputs queue exists
                var inputsField = typeof(PlayerInput).GetField("inputs", BindingFlags.Instance | BindingFlags.NonPublic);
                if (inputsField != null && inputsField.GetValue(m_Player.input) == null)
                {
                    inputsField.SetValue(m_Player.input, new Queue<InputInfo>());
                }
            }

            // Simulate equipment
            if (m_Player != null && m_Player.equipment != null)
            {
                m_Player.equipment.simulate(m_SimulationFrame, m_PrimaryAttack, EAttackInputFlags.None, m_IsReloading);
                
                // Add explicit simulation for UseableGun to trigger tockShoot and other internal logic
                if (m_Player.equipment.useable != null)
                {
                    m_Player.equipment.useable.simulate(m_SimulationFrame, m_IsReloading);
                }
            }

            // Simulate input packet for movement
            SimulateInput();

            // Reset flags
            // Не сбрасываем m_PrimaryAttack сразу, если это мелишка и она должна быть "зажата"
            // Но в следующем тике FixedUpdate мы его все равно пересчитаем
            m_PendingInputs.Clear();

            m_LastPosition = transform.position;

            // Inactivity reset
            if (m_SimulationFrame % 100 == 0 && m_Player != null)
            {
                if (m_Player.channel != null && m_Player.channel.owner != null)
                    m_Player.channel.owner.timeLastPacketWasReceivedFromClient = Time.realtimeSinceStartup;

                if (m_Player.input != null)
                {
                    var lastInputedField = typeof(PlayerInput).GetField("lastInputed", BindingFlags.Instance | BindingFlags.NonPublic);
                    if (lastInputedField != null) lastInputedField.SetValue(m_Player.input, Time.realtimeSinceStartup);

                    var hasInputedField = typeof(PlayerInput).GetField("hasInputed", BindingFlags.Instance | BindingFlags.NonPublic);
                    if (hasInputedField != null) hasInputedField.SetValue(m_Player.input, true);
                }
            }
            
            if (m_Player != null && m_Player.movement != null)
            {
                m_Player.movement.simulate();
            }
        }

        private bool IsOutOfAmmo()
        {
            if (m_Player.equipment.asset is ItemGunAsset gun && m_Player.equipment.useable is UseableGun useableGun)
            {
                var ammoField = typeof(UseableGun).GetField("ammo", BindingFlags.Instance | BindingFlags.NonPublic);
                if (ammoField != null)
                {
                    object ammoVal = ammoField.GetValue(useableGun);
                    if (ammoVal != null)
                    {
                        return (byte)ammoVal < gun.ammoPerShot;
                    }
                }
            }
            return false;
        }

        private void ApplyEvasiveMovement()
        {
            if (m_Target == null && m_TargetZombie == null) return;

            if (Time.time > m_HealingStrafeTimer)
            {
                m_HealingStrafeTimer = Time.time + UnityEngine.Random.Range(0.8f, 1.8f);
                m_HealingStrafeDirection *= -1; // Change strafe direction
            }

            // Find target position
            Vector3 targetPos = m_Target != null ? m_Target.transform.position : m_TargetZombie!.transform.position;
            Vector3 dirToTarget = targetPos - transform.position;
            dirToTarget.y = 0;
            
            if (dirToTarget.sqrMagnitude > 0.01f)
            {
                // Calculate strafe vector (perpendicular to direction to target)
                Vector3 strafeDir = Vector3.Cross(dirToTarget.normalized, Vector3.up) * m_HealingStrafeDirection;
                
                // Mix current movement with strafe
                // If m_MoveDirection was zero (standing still), bot will just strafe
                // If it was moving (e.g. retreating), it will move diagonally
                m_MoveDirection = (m_MoveDirection + strafeDir * 1.2f).normalized;
            }
        }

        private void SimulateInput()
        {
            if (m_Player == null || m_Player.input == null || m_Player.input.serversidePackets == null) return;

            // ВОЗВРАЩАЕМ ОЧИСТКУ ОЧЕРЕДИ: Это критично для устранения инпут-лага
            while (m_Player.input.serversidePackets.Count > 1)
            {
                m_Player.input.serversidePackets.Dequeue();
            }

            Vector3 localMove = transform.InverseTransformDirection(m_MoveDirection);
            
            byte horizontal = 1;
            byte vertical = 1;

            // Threshold-based analog input calculation
            if (localMove.z > 0.1f) vertical = 2;
            else if (localMove.z < -0.1f) vertical = 0;

            if (localMove.x > 0.1f) horizontal = 2;
            else if (localMove.x < -0.1f) horizontal = 0;

            // Left empty - allowed CharacterController to handle deceleration natively

            // No double increment of m_SimulationFrame here; FixedUpdate does it.

            WalkingPlayerInputPacket packet = new WalkingPlayerInputPacket
            {
                yaw = m_Yaw,
                pitch = m_Pitch,
                clientSimulationFrameNumber = m_SimulationFrame,
                analog = (byte)((horizontal << 4) | vertical),
                clientPosition = transform.position,
                keys = 0,
                primaryAttack = m_PrimaryAttack,
                secondaryAttack = EAttackInputFlags.None,
                clientsideInputs = m_PendingInputs.Count > 0 ? new List<PlayerInputPacket.ClientRaycast>(m_PendingInputs) : null,
                recov = m_Player.input.recov
            };

            if (m_IsSprinting && vertical == 2)
            {
                packet.keys |= (byte)(1 << 5); // Sprint bit
            }

            

            
            if (m_SimulationFrame % 4 == 0) 
            {
                if (m_JumpFrames > 0) 
                { 
                    packet.keys |= 1; 
                    m_JumpFrames = 0; 
                }
                m_Player.input.serversidePackets.Enqueue(packet);
            }
        }

        private void OnPathComplete(Path p)
        {
            if (!p.error)
            {
                m_Path = p;
                
                // Находим лучшую точку для начала пути (ближайшую, которая не находится сзади)
                int bestIndex = 0;
                float minDistance = float.MaxValue;

                // Проверяем первые 10 точек
                int searchLimit = Math.Min(m_Path.vectorPath.Count, 10);
                for (int i = 0; i < searchLimit; i++)
                {
                    Vector3 wp = m_Path.vectorPath[i];
                    float dist = Vector3.Distance(transform.position, wp);
                    
                    Vector3 toWp = wp - transform.position;
                    toWp.y = 0;
                    
                    // Если мы движемся, проверяем не находится ли точка сзади
                    if (m_Player.movement.velocity.sqrMagnitude > 0.1f)
                    {
                        if (Vector3.Dot(m_Player.movement.velocity.normalized, toWp.normalized) < -0.2f && dist > 1.0f)
                        {
                            continue;
                        }
                    }

                    if (dist < minDistance)
                    {
                        minDistance = dist;
                        bestIndex = i;
                    }
                }

                m_CurrentPathIndex = bestIndex;
            }
        }

        private void UpdateAI()
        {
            bool heavyTick = m_SimulationFrame % 4 == 0;

            if (heavyTick)
            {
                if (m_Config.DebugLogging)
                {
                    m_Logger.LogInformation($"Bot {m_Player.name} UpdateAI tick, frame {m_SimulationFrame}, ZombieDefense: {m_Profile.EnableZombieDefense}, Target: {(m_Target != null ? m_Target.name : "null")}, ZombieTarget: {(m_TargetZombie != null ? m_TargetZombie.gameObject.name : "null")}");
                    
                    // Проверка: видит ли физика хоть что-то на слое 14 или 10
                    Collider[] testHits = Physics.OverlapSphere(transform.position, 30f, (1 << 10) | (1 << 14));
                    m_Logger.LogInformation($"DIAGNOSTIC: OverlapSphere(30m, layer 10|14) found {testHits.Length} colliders");
                    foreach(var h in testHits) {
                        m_Logger.LogInformation($"DIAGNOSTIC: Hit {h.name} on layer {h.gameObject.layer} tag {h.tag}");
                    }
                }
            }

            // 1. Поиск целей (раз в 4 кадра)
            if (heavyTick)
            {
                FindTarget(); // Ищем игроков
                
                // ОБЯЗАТЕЛЬНО вызываем поиск зомби, если включено
                if (m_Profile.EnableZombieDefense)
                {
                    FindZombieTarget(); 
                }

                // Сразу проверяем видимость игрока, если он есть
                if (m_Target != null)
                {
                    Vector3 playerAimPos = m_Target.look != null ? m_Target.look.aim.position - Vector3.up * 0.45f : m_Target.transform.position + Vector3.up * 1.1f;
                    m_HasTargetInSight = HasLineOfSight(playerAimPos);
                }
                else
                {
                    m_HasTargetInSight = false;
                }
            }

            // ПРОВЕРКА: Если у нас есть зомби-цель, но нет игрока, мы ДОЛЖНЫ работать дальше
            if (m_Target == null && m_TargetZombie == null)
            {
                m_MoveDirection = Vector3.zero;
                return;
            }

            // Логика приоритета целей
            if (m_Profile.EnableZombieDefense && m_TargetZombie != null)
            {
                float zombieDist = Vector3.Distance(transform.position, m_TargetZombie.transform.position);
                
                // ПРИОРИТЕТ 1: Самооборона (зомби очень близко)
                if (zombieDist < m_Profile.ZombieThreatRadius)
                {
                    m_IsTargetingZombie = true;
                }
                // ПРИОРИТЕТ 2: Игрок не виден, а зомби виден (переключаемся на зомби)
                else if (!m_HasTargetInSight || m_Target == null)
                {
                    m_IsTargetingZombie = true;
                }
                // ПРИОРИТЕТ 3: Игрок виден - он важнее зомби, который далеко
                else
                {
                    m_IsTargetingZombie = false;
                }
            }
            else
            {
                m_IsTargetingZombie = false;
            }

            // Если защита выключена, но цель-зомби осталась, сбрасываем её
            if (!m_Profile.EnableZombieDefense && m_IsTargetingZombie)
            {
                m_TargetZombie = null;
                m_IsTargetingZombie = false;
            }

            // Определяем текущую боевую цель
            Vector3 combatTargetPos;
            Vector3 combatAimPos;
            float combatDistance;
            bool isTargetVisible;

            // Определяем дистанцию атаки на основе оружия
            float attackRange = m_Profile.AttackRange;
            bool isMelee = false;
            ItemMeleeAsset? meleeAsset = m_Player.equipment.asset as ItemMeleeAsset;
            if (meleeAsset != null)
            {
                isMelee = true;
                // Используем реальную дальность оружия из ассета, если она есть
                attackRange = (meleeAsset.range > 0.5f) ? meleeAsset.range : 2.5f;
            }
            else if (m_IsUsingMeleeFallback)
            {
                isMelee = true;
                attackRange = 2.5f;
            }

            if (m_IsTargetingZombie && m_TargetZombie != null)
            {
                combatTargetPos = m_TargetZombie.transform.position;
                combatAimPos = combatTargetPos + Vector3.up * 1.5f; // Целимся примерно в голову зомби
                combatDistance = Vector3.Distance(transform.position, combatTargetPos);
                
                // Для зомби проверяем видимость отдельно, так как m_HasTargetInSight хранит видимость ИГРОКА
                if (heavyTick)
                {
                    isTargetVisible = HasLineOfSight(combatAimPos);
                }
                else
                {
                    // В обычных тиках полагаемся на то, что зомби либо виден (был найден в FindZombieTarget), либо нет
                    isTargetVisible = true; // Упрощенно, так как FindZombieTarget проверяет LoS
                }

                if (m_IsTargetingZombie && combatDistance < m_Profile.ZombieThreatRadius)
                {
                    // Если зомби ближе чем угроза, мы всегда считаем его приоритетным для атаки
                    if (isMelee && meleeAsset != null) attackRange = (meleeAsset.range > 0.5f) ? meleeAsset.range : 2.5f;
                    else attackRange = m_Profile.ZombieThreatRadius;
                }
            }
            else if (m_Target != null)
            {
                combatTargetPos = m_Target.transform.position;
                combatAimPos = m_Target.look != null ? m_Target.look.aim.position - Vector3.up * 0.45f : combatTargetPos + Vector3.up * 1.1f;
                combatDistance = Vector3.Distance(transform.position, combatTargetPos);
                isTargetVisible = m_HasTargetInSight;
            }
            else 
            {
                // Если нет целей, патрулируем (направление уже задано в PatrolState)
                if (m_MoveDirection.sqrMagnitude > 0.01f)
                {
                    m_TargetYaw = (Mathf.Atan2(m_MoveDirection.x, m_MoveDirection.z) * Mathf.Rad2Deg);
                    m_TargetPitch = 90f;
                }
                return;
            }

            // Поворот к боевой цели
            Vector3 dirToCombat = combatTargetPos - transform.position;
            if (dirToCombat.sqrMagnitude > 0.01f)
            {
                m_TargetYaw = (Mathf.Atan2(dirToCombat.x, dirToCombat.z) * Mathf.Rad2Deg);
            }

            Vector3 eyePos = m_Player.look != null ? m_Player.look.aim.position : transform.position + Vector3.up * 1.5f;
            Vector3 direction = combatAimPos - eyePos;
            float aimDistance = direction.magnitude;

            if (aimDistance > 0.1f)
            {
                m_TargetPitch = (Mathf.Asin(Mathf.Clamp(direction.y / aimDistance, -1f, 1f)) * -Mathf.Rad2Deg) + 90f;
            }

            if (heavyTick)
            {
                m_IsSprinting = combatDistance > m_Profile.ChaseParams.StopDistance && !m_IsTargetingZombie; // Не спринтим если отбиваемся от зомби
            }

            // Если видим боевую цель и она в радиусе атаки (или это зомби рядом)
            if (combatDistance <= attackRange && isTargetVisible)
            {
                // Если зомби совсем близко, можем пятиться или стоять
                if (m_IsTargetingZombie && combatDistance < m_Profile.ChaseParams.RetreatDistance && !isMelee)
                {
                    // Пытаемся немного отойти назад от зомби (только если у нас не холодное оружие)
                    Vector3 backDir = -dirToCombat.normalized;
                    backDir.y = 0;
                    m_MoveDirection = backDir * m_Profile.ZombieRetreatSpeedMultiplier;
                }
                else if (combatDistance < m_Profile.ChaseParams.MeleeRetreatDistance && isMelee)
                {
                    // Слишком близко - отходим назад более решительно
                    Vector3 backDir = -dirToCombat.normalized;
                    backDir.y = 0;
                    m_MoveDirection = backDir * m_Profile.ChaseParams.MeleeRetreatSpeedMultiplier;
                }
                else if (combatDistance < m_Profile.ChaseParams.MeleeStopDistance && isMelee)
                {
                    // Для ближнего боя стоим на комфортной дистанции, чтобы не "липнуть"
                    m_MoveDirection = Vector3.zero;
                    if (m_VelocityField != null) m_VelocityField.SetValue(m_Player.movement, Vector3.zero);
                }
                else if (combatDistance < m_Profile.ChaseParams.StopDistance && !isMelee)
                {
                    // Если бот занят (лечится, перезаряжается) или у него кончились патроны,
                    // он не должен стоять на месте, а должен маневрировать.
                    if (m_IsReloading || m_IsHealing || IsOutOfAmmo())
                    {
                        ApplyEvasiveMovement();
                    }
                    else
                    {
                        m_MoveDirection = Vector3.zero;
                        if (m_VelocityField != null) m_VelocityField.SetValue(m_Player.movement, Vector3.zero);
                    }
                }
                else if (isMelee)
                {
                    // Если мелишник, продолжаем идти к цели пока не подойдем вплотную
                    // Не снижаем скорость при приближении, чтобы не "тормозить" перед ударом
                    m_MoveDirection = dirToCombat.normalized;
                }

                m_IsSprinting = isMelee && combatDistance > m_Profile.ChaseParams.MeleeSprintDistance; // Отключаем спринт для плавного торможения
                HandleCombat();
                
                // Если мы отвлекаемся на зомби, прерываем навигацию к игроку
                if (m_IsTargetingZombie) return;
            }

            // 1. Прямое движение если цель видна (даже если вне радиуса атаки)
            if (isTargetVisible)
            {
                // Если мы целимся в зомби, то движемся к нему, если он далеко, или стоим
                Vector3 movePos = (m_IsTargetingZombie && m_TargetZombie != null) ? combatTargetPos : (m_Target != null ? m_Target.transform.position : transform.position);
                Vector3 moveDir = (movePos - transform.position);
                moveDir.y = 0;

                // Если мы УЖЕ находимся в радиусе атаки/остановки (m_MoveDirection уже установлен выше),
                // то НЕ перезаписываем его здесь.
                if (combatDistance <= attackRange)
                {
                    // Оставляем m_MoveDirection таким, каким его установила боевая логика выше
                }
                else if (!m_IsTargetingZombie && m_Target != null)
                {
                    float playerDist = Vector3.Distance(transform.position, m_Target.transform.position);
                    // Если мы с мечом, не тормозим при приближении к игроку, пока не войдем в attackRange
                    float distFactor = isMelee ? 1.0f : Mathf.Clamp01(playerDist / (m_Profile.AttackRange * 1.5f));
                    m_MoveDirection = moveDir.normalized * distFactor;
                }
                else
                {
                    // Если зомби виден, но не слишком близко - идем к нему, если близко - стоим/пятимся (уже обработано выше)
                    // Для мелишников сокращаем дистанцию до MeleeStopDistance метров, прежде чем сработает логика стояния
                    float minMoveDist = isMelee ? m_Profile.ChaseParams.MeleeStopDistance : m_Profile.ChaseParams.StopDistance;
                    if (combatDistance > minMoveDist)
                    {
                        m_MoveDirection = moveDir.normalized;
                    }
                }
                m_Path = null;
            }
            // 2. Навигация если цель не видна
            else if (!m_IsTargetingZombie && m_Target != null)
            {
                if (heavyTick) NavigateTo(m_Target.transform.position);
            }
            else
            {
                m_MoveDirection = Vector3.zero;
            }

            }

        private List<Zombie> m_ZombiesInRadius = new List<Zombie>();
        private List<Player> m_PlayersInRadius = new List<Player>();

        private void FindZombieTarget()
        {
            if (m_Config.DebugLogging && m_SimulationFrame % 100 == 0)
            {
                m_Logger.LogInformation($"Bot {m_Player.name} FindZombieTarget start, regions: {(ZombieManager.regions != null ? ZombieManager.regions.Length.ToString() : "null")}");
            }

            if (!m_Profile.EnableZombieDefense) return;

            // Ищем зомби в радиусе ZombieThreatRadius
            float closestDist = m_Profile.ZombieThreatRadius;
            float lookupSqrRadius = m_Profile.ZombieThreatRadius * m_Profile.ZombieThreatRadius;
            Zombie? bestZombie = null;

            if (ZombieManager.regions == null) return;
            
            m_ZombiesInRadius.Clear();
            ZombieManager.getZombiesInRadius(transform.position, lookupSqrRadius, m_ZombiesInRadius);

            foreach (var zombie in m_ZombiesInRadius)
            {
                if (zombie != null && !zombie.isDead)
                {
                    float dist = Vector3.Distance(transform.position, zombie.transform.position);
                    if (dist < closestDist)
                    {
                        Vector3 targetLookPos = zombie.transform.position;
                        if (zombie.isMega) targetLookPos += Vector3.up * 2.5f;
                        else targetLookPos += Vector3.up * 1.5f;

                        if (HasLineOfSight(targetLookPos))
                        {
                            closestDist = dist;
                            bestZombie = zombie;
                        }
                    }
                }
            }
            
            if (bestZombie != m_TargetZombie)
            {
                if (m_Config.DebugLogging)
                {
                    if (bestZombie != null)
                    {
                        m_Logger.LogInformation($"Bot {m_Player.name} found zombie target at {closestDist:F1}m");
                    }
                    else
                    {
                        m_Logger.LogInformation($"Bot {m_Player.name} lost zombie target");
                    }
                }
            }
            m_TargetZombie = bestZombie;
        }

        private void CheckForObstacles()
        {
            if (Time.time < m_LastJumpTime + JUMP_COOLDOWN) return;

            Vector3 rayDir = m_MoveDirection.normalized;
            Vector3 rayStartLower = transform.position + Vector3.up * 0.5f;
            Vector3 rayStartUpper = transform.position + Vector3.up * 1.8f;

            // Расширенная маска: учитываем окружение и баррикады
            int collisionMask = RayMasks.BLOCK_COLLISION | RayMasks.ENVIRONMENT | (1 << 15) | (1 << 16);

            if (Physics.Raycast(rayStartLower, rayDir, out var hitLower, m_Config.ObstacleRayDistance + 0.2f, collisionMask))
            {
                // Игнорируем наклонную поверхность (землю/холмы). Если угол слишком пологий - это не забор!
                float slopeAngle = Vector3.Angle(Vector3.up, hitLower.normal);
                if (slopeAngle < 60f)
                {
                    return; // Это склон, не нужно прыгать
                }

                // Если верх свободен — это забор, смело прыгаем
                if (!Physics.Raycast(rayStartUpper, rayDir, m_Config.ObstacleRayDistance + 0.2f, collisionMask))
                {
                    m_JumpFrames = 10; m_LastJumpTime = Time.time;
                }
            }

            // Абсолютный fallback для застревания в глухих углах, домах или деревьях
            if (m_StuckDuration > 0.5f && Time.time > m_LastJumpTime + JUMP_COOLDOWN)
            {
                m_JumpFrames = 10;
                m_LastJumpTime = Time.time;
                m_StuckDuration = 0f;
            }
        }

        private void ApplyAvoidance()
        {
            Vector3 avoidanceVector = Vector3.zero;
            int neighborCount = 0;

            // Избегаем зомби
            m_ZombiesInRadius.Clear();
            ZombieManager.getZombiesInRadius(transform.position, m_Config.AvoidanceRadius * m_Config.AvoidanceRadius, m_ZombiesInRadius);
            foreach (var zombie in m_ZombiesInRadius)
            {
                if (zombie == null || zombie.isDead) continue;
                Vector3 diff = transform.position - zombie.transform.position;
                diff.y = 0;
                float dist = diff.magnitude;

                if (dist < 0.01f)
                {
                    avoidanceVector += transform.right;
                    neighborCount++;
                    continue;
                }

                float weight = 1.0f - (dist / m_Config.AvoidanceRadius);
                avoidanceVector += diff.normalized * weight * m_Config.AvoidanceStrength;
                neighborCount++;
            }

            // Избегаем игроков (и других ботов)
            foreach (var client in Provider.clients)
            {
                var player = client.player;
                if (player == null || player == m_Player || player.life.isDead) continue;
                
                Vector3 diff = transform.position - player.transform.position;
                diff.y = 0;
                float dist = diff.magnitude;

                if (dist > m_Config.AvoidanceRadius) continue;

                if (dist < 0.01f)
                {
                    avoidanceVector += transform.right;
                    neighborCount++;
                    continue;
                }

                float weight = 1.0f - (dist / m_Config.AvoidanceRadius);
                avoidanceVector += diff.normalized * weight * m_Config.AvoidanceStrength;
                neighborCount++;
            }

            // ИЗБЕГАНИЕ СТЕН И УГЛОВ (ГЕОМЕТРИЯ)
            // Если бот упирается лицом в стену, "усы" помогают соскользнуть вдоль неё!
            if (m_MoveDirection.sqrMagnitude > 0.01f)
            {
                // Используем направление, куда реально СМОТРИТ бот, чтобы лучи не дергались
                Vector3 sightDir = transform.forward;
                Vector3 origin = transform.position + Vector3.up * 1f;

                // Левый ус
                if (Physics.Raycast(origin, Quaternion.Euler(0, -45, 0) * sightDir, out var hitLeft, 1.8f, RayMasks.BLOCK_COLLISION))
                {
                    avoidanceVector += hitLeft.normal * (1.8f - hitLeft.distance) * 2f;
                    neighborCount++;
                }
                // Правый ус
                if (Physics.Raycast(origin, Quaternion.Euler(0, 45, 0) * sightDir, out var hitRight, 1.8f, RayMasks.BLOCK_COLLISION))
                {
                    avoidanceVector += hitRight.normal * (1.8f - hitRight.distance) * 2f;
                    neighborCount++;
                }
                // Прямой ус
                if (Physics.Raycast(origin, sightDir, out var hitFront, 2.0f, RayMasks.BLOCK_COLLISION))
                {
                    avoidanceVector += hitFront.normal * (2.0f - hitFront.distance) * 3f;  // Сильнее отталкиваемся от преграды впереди
                    neighborCount++;
                }
            }

            if (neighborCount > 0 && avoidanceVector.sqrMagnitude > 0.01f)
            {
                Vector3 moveIntent = m_MoveDirection;
                float intentPower = moveIntent.magnitude;

                // Смешиваем текущее намерение идти с вектором отталкивания от стен
                float avoidanceWeight = intentPower > 0.1f ? 0.75f : 1.0f;
                Vector3 newDir = Vector3.Lerp(moveIntent, avoidanceVector.normalized * intentPower, avoidanceWeight).normalized;

                // Не даем боту задрать нос в потолок
                newDir.y = 0;

                // Сохраняем плавное перетекание, а не резкий скачок
                m_MoveDirection = Vector3.Lerp(moveIntent, newDir * intentPower, 0.5f);
            }
        }

        public void NavigateTo(Vector3 targetPos)
        {
            if (Time.time > m_NextPathUpdateTime)
            {
                m_NextPathUpdateTime = Time.time + m_Profile.PathUpdateInterval;
                if (AstarPath.active != null)
                {
                    // Делаем 1-в-1 как в классическом ai плагине с использованием компонента Seeker!
                    Seeker seeker = GetComponent<Seeker>();
                    if (seeker == null) seeker = gameObject.AddComponent<Seeker>();
                    
                    seeker.StartPath(transform.position, targetPos, OnPathComplete);
                }
            }

            if (m_Path != null && m_Path.vectorPath != null && m_CurrentPathIndex < m_Path.vectorPath.Count)
            {
                // Улучшенная логика прохождения точек: если застряли, пытаемся переключиться на следующую видимую точку
                bool isStuckAtCorner = m_StuckDuration > 0.3f;

                while (m_CurrentPathIndex < m_Path.vectorPath.Count)
                {
                    Vector3 wp = m_Path.vectorPath[m_CurrentPathIndex];
                    Vector3 toWp = wp - transform.position;
                    toWp.y = 0;

                    float dist = toWp.magnitude;
                    
                    // Если точка достигнута ИЛИ если мы застряли и следующая точка видна
                    if (dist < m_Profile.WaypointDistance || (isStuckAtCorner && m_CurrentPathIndex + 1 < m_Path.vectorPath.Count && HasLineOfSight(m_Path.vectorPath[m_CurrentPathIndex + 1])))
                    {
                        m_CurrentPathIndex++;
                        if (isStuckAtCorner) m_StuckDuration = 0; // Сбрасываем счетчик застревания при успешном пропуске точки
                    }
                    else
                    {
                        break;
                    }
                }

                if (m_CurrentPathIndex < m_Path.vectorPath.Count)
                {
                    Vector3 targetWaypoint = m_Path.vectorPath[m_CurrentPathIndex];
                    Vector3 toWaypoint = targetWaypoint - transform.position;
                    toWaypoint.y = 0;

                    if (toWaypoint.sqrMagnitude > 0.01f)
                    {
                        m_MoveDirection = toWaypoint.normalized;

                        // ВАЖНО: Если мы застряли на углу, принудительно заставляем бота прыгать чаще.
                        // Мы удалили ручной "nudge", так как метод ApplyAvoidance() сам плавно отталкивает бота от стен!
                        if (isStuckAtCorner)
                        {
                            if (m_StuckDuration > 0.8f && Time.time > m_LastJumpTime + 0.5f)
                            {
                                m_JumpFrames = 10; m_LastJumpTime = Time.time;
                            }
                        }
                    }
                    else
                    {
                        m_MoveDirection = Vector3.zero;
                    }
                }
                else
                {
                    m_MoveDirection = Vector3.zero;
                    m_Path = null;
                }
            }
            else
            {
                // Если пути нет, но мы идем патрулировать - идем напрямую как fall-back
                if (true) {
                    Vector3 toTq = targetPos - transform.position;
                    toTq.y = 0;
                    m_MoveDirection = toTq.normalized;
                } else {
                    m_MoveDirection = Vector3.zero;
                }
            }
        }

        private void HandleCombat()
        {
            if (m_Target == null && m_TargetZombie == null) return;

            // Проверяем, что в руках хоть что-то есть
            if (m_Player.equipment.asset == null)
            {
                if (m_SimulationFrame % 100 == 0 && !m_IsEquipping && Time.time > m_EquipFinishedTime)
                {
                    EquipWeapon().Forget();
                }
                return;
            }

            // Если в руках не то, что должно быть по конфигу - запускаем проверку переключения
            // Но НЕ выходим из боя, если в руках есть хоть какое-то оружие (чтобы мог отбиться топором)
            if (m_Player.equipment.itemID != m_Profile.Weapon.ItemID)
            {
                if (m_SimulationFrame % 50 == 0 && !m_IsEquipping) CheckEquippedWeapon();
                
                // Если в руках не оружие вообще - тогда выходим
                if (!(m_Player.equipment.asset is ItemGunAsset) && !(m_Player.equipment.asset is ItemMeleeAsset))
                {
                    return;
                }
            }
            
            // Basic weapon checks
            if (m_Player.equipment.IsEquipAnimationFinished && !m_Player.equipment.isBusy)
            {
                // Check if currently equipping
                if (Time.time < m_EquipFinishedTime) return; 

                // Check if busy with other actions (like reloading or healing)
                if (m_IsReloading || m_IsHealing) return;

                // Check tactical delays
                if (Time.time < m_ReactionFinishedTime) return;

                if (Time.time > m_NextFireTime)
                {
                    Shoot();
                }
            }
        }

        public void Shoot()
        {
            if (m_Player.equipment.asset is ItemGunAsset gun)
            {
                m_ShouldShootNextTick = true;
            }
            else if (m_Player.equipment.asset is ItemMeleeAsset melee)
            {
                m_ShouldShootNextTick = true;
            }
        }

        private void CheckEquippedWeapon()
        {
            if (m_IsHealing || m_IsReloading || m_IsEquipping || m_Player.equipment == null) return;

            // Если бот должен держать огнестрельное оружие (ItemID в конфиге)
            bool shouldHaveRanged = m_Profile.Weapon.ItemID != 0;
            bool isHoldingRanged = m_Player.equipment.asset is ItemGunAsset;
            bool isHoldingMelee = m_Player.equipment.asset is ItemMeleeAsset;

            // Логика перехода на ближний бой при отсутствии патронов
            if (shouldHaveRanged && IsOutOfAmmo())
            {
                // Проверяем, есть ли магазины вообще
                bool hasMagazines = false;
                ushort magId = 0;
                if (m_Player.equipment.asset is ItemGunAsset gun) magId = gun.getMagazineID();
                
                if (magId != 0 && m_Player.inventory != null)
                {
                    for (byte page = 0; page < PlayerInventory.PAGES; page++)
                    {
                        var items = m_Player.inventory.items[page];
                        if (items == null) continue;
                        for (byte i = 0; i < items.getItemCount(); i++)
                        {
                            var itemJar = items.getItem(i);
                            if (itemJar != null && itemJar.item != null && itemJar.item.id == magId)
                            {
                                hasMagazines = true;
                                break;
                            }
                        }
                        if (hasMagazines) break;
                    }
                }

                // Если магазинов нет, ищем любое оружие ближнего боя в инвентаре
                if (!hasMagazines && !isHoldingMelee)
                {
                    if (m_Config.DebugLogging)
                        m_Logger.LogInformation($"Bot {m_Player.name} is out of ammo and magazines, searching for melee fallback");

                    (byte page, byte x, byte y, ushort id) meleeItem = (0, 0, 0, 0);
                    bool foundMelee = false;

                    for (byte p = 0; p < PlayerInventory.PAGES; p++)
                    {
                        var items = m_Player.inventory.items[p];
                        if (items == null) continue;
                        for (byte i = 0; i < items.getItemCount(); i++)
                        {
                            var itemJar = items.getItem(i);
                            if (itemJar != null && itemJar.item != null)
                            {
                                if (Assets.find(EAssetType.ITEM, itemJar.item.id) is ItemMeleeAsset)
                                {
                                    meleeItem = (p, itemJar.x, itemJar.y, itemJar.item.id);
                                    foundMelee = true;
                                    break;
                                }
                            }
                        }
                        if (foundMelee) break;
                    }

                    if (foundMelee)
                    {
                        if (m_Config.DebugLogging)
                            m_Logger.LogInformation($"Bot {m_Player.name} found melee fallback {meleeItem.id}, equipping");
                        
                        m_IsUsingMeleeFallback = true;
                        m_Player.equipment.ServerEquip(meleeItem.page, meleeItem.x, meleeItem.y);
                        m_EquipFinishedTime = Time.time + 1.5f;
                        return;
                    }
                }
            }
            else if (shouldHaveRanged && !IsOutOfAmmo() && m_IsUsingMeleeFallback)
            {
                // Если патроны появились (например, админ выдал), возвращаемся к основному оружию
                if (m_Config.DebugLogging)
                    m_Logger.LogInformation($"Bot {m_Player.name} has ammo again, switching back to primary");
                m_IsUsingMeleeFallback = false;
                EquipWeapon().Forget();
                return;
            }

            // Стандартная логика проверки (если мы не в режиме принудительного ближнего боя)
            if (!m_IsUsingMeleeFallback)
            {
                if (shouldHaveRanged && !isHoldingRanged)
                {
                    if (m_Config.DebugLogging)
                        m_Logger.LogInformation($"Bot {m_Player.name} is holding wrong weapon (Melee: {isHoldingMelee}), switching to primary {m_Profile.Weapon.ItemID}");
                    
                    EquipWeapon().Forget();
                }
                else if (!shouldHaveRanged && !isHoldingMelee)
                {
                    if (m_Config.DebugLogging)
                        m_Logger.LogInformation($"Bot {m_Player.name} is holding nothing, attempting to equip.");
                    EquipWeapon().Forget();
                }
            }
        }

        private void StartReload()
        {
            if (m_IsReloading) return;

            m_IsReloading = true;
            float reloadTime = 2.5f; // Default reload time

            if (m_Player.equipment.asset is ItemGunAsset gun)
            {
                // Try to use reload time from asset if possible, or just a reasonable default
                reloadTime = 2.0f + gun.fireDelay * 10f; 
            }

            m_ReloadFinishedTime = Time.time + reloadTime;
            
            // Trigger reload visual/sound for others
            if (m_Player.equipment.useable is UseableGun useableGun)
            {
                // We can't easily call internal reload methods without many arguments,
                // so we just simulate the state and wait.
                // But we can trigger the reload sound/effect via alert
                EffectAsset? reloadEffect = Assets.find(EAssetType.EFFECT, 8) as EffectAsset;
                if (reloadEffect != null)
                {
                    EffectManager.triggerEffect(new TriggerEffectParameters(reloadEffect)
                    {
                        position = transform.position,
                        relevantDistance = EffectManager.SMALL
                    });
                }
            }
        }

        private void CompleteReload()
        {
            if (m_Player.equipment.useable is UseableGun useableGun && m_Player.equipment.asset is ItemGunAsset gun)
            {
                var ammoField = typeof(UseableGun).GetField("ammo", BindingFlags.Instance | BindingFlags.NonPublic);
                if (ammoField != null)
                {
                    // Find magazine capacity
                    byte capacity = 30;
                    ushort magId = gun.getMagazineID();
                    var magAsset = Assets.find(EAssetType.ITEM, magId) as ItemMagazineAsset;
                    if (magAsset != null) capacity = magAsset.amount;
                    
                    ammoField.SetValue(useableGun, capacity);
                    
                    // Also update the item state so it's saved and synced
                    if (m_Player.equipment.state != null && m_Player.equipment.state.Length >= 11)
                    {
                        m_Player.equipment.state[10] = capacity;
                        m_Player.equipment.sendUpdateState();
                    }

                    // БЕСКОНЕЧНЫЕ ПАТРОНЫ: Если у бота в инвентаре нет магазинов, добавляем один
                    if (m_Player.inventory != null && magId != 0)
                    {
                        bool hasMag = false;
                        for (byte page = 0; page < PlayerInventory.PAGES; page++)
                        {
                            var items = m_Player.inventory.items[page];
                            if (items == null) continue;
                            for (byte i = 0; i < items.getItemCount(); i++)
                            {
                                var itemJar = items.getItem(i);
                                if (itemJar != null && itemJar.item != null && itemJar.item.id == magId)
                                {
                                    hasMag = true;
                                    break;
                                }
                            }
                            if (hasMag) break;
                        }

                        if (!hasMag)
                        {
                            if (m_Config.DebugLogging)
                                m_Logger.LogInformation($"Bot {m_Player.name} out of magazines, adding magazine {magId}");
                            m_Player.inventory.tryAddItem(new Item(magId, true), true);
                        }
                    }
                }
            }
        }

        private void CompleteHealing()
        {
            if (m_Player == null || m_Player.life == null) return;
            
            // Apply healing
            m_Player.life.askHeal(100, true, true);
            
            // Re-equip weapon
            EquipWeapon().Forget();
        }

        private async UniTaskVoid PerformHealingSequence(ushort medicalId, byte page, byte x, byte y)
        {
            if (m_Player == null) return;
            string botName = m_Profile?.PlayerName ?? "Unknown";

            try
            {
                // Защита от кика за AFK во время лечения
                if (m_Player.channel.owner != null)
                {
                    m_Player.channel.owner.timeLastPacketWasReceivedFromClient = Time.realtimeSinceStartup;
                }

                // 1. Убираем текущее оружие
                m_Player.equipment.dequip();
                await UniTask.Delay(500);

                if (this == null || m_Player == null || m_Player.life.isDead) return;

                // 2. Экипируем предмет (сначала сбрасываем isBusy если багнулось)
                m_Player.equipment.isBusy = false;
                m_Player.equipment.ServerEquip(page, x, y);
                
                // 3. Ждем пока предмет РЕАЛЬНО экипируется
                float timeout = Time.time + 3.0f;
                while (Time.time < timeout)
                {
                    if (this == null || m_Player == null || m_Player.life.isDead) return;
                    if (m_Player.equipment.useable is UseableConsumeable)
                        break;
                    await UniTask.Delay(100);
                }

                if (this == null || m_Player == null || m_Player.life.isDead) return;

                if (m_Player.equipment.useable == null || !(m_Player.equipment.useable is UseableConsumeable)) {
                    // Fallback to instantly heal without equipping it
                    m_Logger.LogWarning($"Bot {botName} could not physically equip {medicalId}, instantly applying effect.");
                    m_Player.life.askHeal(100, true, true);
                    try { m_Player.inventory.removeItem(page, m_Player.inventory.getIndex(page, x, y)); } catch {}
                    
                    // Always clear healing lock if we exit early
                    m_IsHealing = false;
                    EquipWeapon().Forget();
                    return;
                }

                if (m_Player.equipment.useable is UseableConsumeable useable)
                {
                    // Ждем завершения анимации экипировки
                    float equipWaitTimeout = Time.time + 2.0f;
                    while (!m_Player.equipment.IsEquipAnimationFinished && Time.time < equipWaitTimeout)
                    {
                        if (this == null || m_Player == null || m_Player.life.isDead) return;
                        await UniTask.Delay(100);
                    }
                    if (this == null || m_Player == null || m_Player.life.isDead) return;
                    
                    await UniTask.Delay(250);
                    if (this == null || m_Player == null || m_Player.life.isDead) return;

                    if (m_Config.DebugLogging)
                        m_Logger.LogInformation($"Bot {botName} starting consume sequence for {medicalId}");

                    // Получаем длительность анимации использования
                    float useDelay = 2.0f;
                    if (m_Player.equipment.asset is ItemConsumeableAsset consumeableAsset)
                    {
                        useDelay = m_Player.animator.GetAnimationLength("Use");
                        if (useDelay < 0.1f) useDelay = 2.0f;
                    }

                    // Сбрасываем флаг занятости, чтобы startPrimary мог сработать
                    m_Player.equipment.isBusy = false;

                    // Принудительно проигрываем анимацию через RPC для всех
                    if (m_Player.channel != null)
                    {
                        var connections = m_Player.channel.GatherRemoteClientConnectionsWithinSphereExcludingOwner(transform.position, EffectManager.MEDIUM);
                        if (connections != null && connections.Count > 0)
                        {
                            if (s_UseableConsumeable_SendPlayConsume != null && s_UseableConsumeable_InvokeMethod != null)
                            {
                                var sendPlayConsume = s_UseableConsumeable_SendPlayConsume.GetValue(null);
                                if (sendPlayConsume != null)
                                {
                                    s_UseableConsumeable_InvokeMethod.Invoke(sendPlayConsume, new object[] { useable.GetNetId(), ENetReliability.Unreliable, connections, (EConsumeMode)0 });
                                }
                            }
                        }
                    }

                    // Запускаем стандартный процесс использования
                    useable.isUsing = true; // Принудительно устанавливаем флаг использования, иначе бинты просто сбросятся
                    if (useable.startPrimary())
                    {
                        // Ждем завершения анимации
                        await UniTask.Delay((int)(useDelay * 1000) + 500);
                    }
                    else
                    {
                        // Если не удалось запустить через startPrimary, пробуем вручную через метод consume
                        if (m_Config.DebugLogging)
                            m_Logger.LogWarning($"Bot {botName} could not startPrimary, triggering consume manually");

                        m_Player.animator.play("Use", false);
                        await UniTask.Delay((int)(useDelay * 1000) + 500);

                        if (this == null || m_Player == null || m_Player.life.isDead) return;

                        // Применяем эффект вручную
                        if (s_UseableConsumeable_ConsumeMethod != null)
                        {
                            try 
                            {
                                s_UseableConsumeable_ConsumeMethod.Invoke(useable, null);
                            }
                            catch (Exception ex)
                            {
                                m_Logger.LogError($"Error invoking consume for bot {botName}: {ex.Message}");
                            }
                        }
                    }
                }
                else
                {
                    m_Logger.LogWarning($"Bot {botName} failed to equip medical item {medicalId} in time.");
                }
            }
            catch (Exception ex)
            {
                m_Logger.LogError($"Error in healing sequence for bot {botName}: {ex.Message}");
            }
            finally
            {
                // 4. Всегда завершаем процесс и возвращаем оружие
                if (this != null && m_Player != null && m_Player.life != null)
                {
                    m_IsHealing = false;
                    m_HealingFinishedTime = 0f;
                    
                    if (!m_Player.life.isDead && m_Player.life.health < (byte)m_Profile.MaxHealth)
                    {
                        m_Player.life.askHeal((byte)m_Profile.MaxHealth, true, true);
                    }

                    if (!m_Player.life.isDead)
                    {
                        EquipWeapon().Forget();
                    }
                }
            }
        }

        private void TryHeal()
        {
            if (m_Player == null || m_Player.inventory == null || m_IsHealing) return;
            
            if (m_Player.channel.owner != null)
            {
                m_Player.channel.owner.timeLastPacketWasReceivedFromClient = Time.realtimeSinceStartup;
            }

            ushort medicalId = 0;
            byte foundPage = 0;
            byte foundX = 0;
            byte foundY = 0;
            bool found = false;
            
            // Find medicine in inventory
            for (byte page = 0; page < PlayerInventory.PAGES; page++)
            {
                var items = m_Player.inventory.items[page];
                if (items == null) continue;
                for (byte i = 0; i < items.getItemCount(); i++)
                {
                    var itemJar = items.getItem(i);
                    if (itemJar == null || itemJar.item == null) continue;
                    if (m_Profile.Healing.MedicalItems.Contains(itemJar.item.id))
                    {
                        medicalId = itemJar.item.id;
                        foundPage = page;
                        foundX = itemJar.x;
                        foundY = itemJar.y;
                        found = true;
                        break;
                    }
                }
                if (found) break;
            }

            if (!found) return;

            // Устанавливаем флаг сразу, чтобы избежать повторных вызовов
            m_IsHealing = true;
            m_HealingFinishedTime = Time.time + 8.0f;
            
            // Запускаем последовательность действий
            PerformHealingSequence(medicalId, foundPage, foundX, foundY).Forget();
            
            if (m_Config.DebugLogging)
                m_Logger.LogInformation($"Bot {m_Player.name} started healing sequence with item {medicalId}");
        }

        private void PerformMeleeAttack(ItemMeleeAsset melee)
        {
            if (m_Player == null || m_Player.look == null || m_Player.equipment == null) return;

            // Сбрасываем таймер следующей атаки
            float interval = m_Profile.AttackInterval;
            if (interval < 0.1f) interval = 0.5f;
            m_NextFireTime = Time.time + interval;

            if (m_Config.DebugLogging)
                m_Logger.LogInformation($"Bot {m_Player.name} performing melee attack with {melee.itemName}");

            if (m_Player.equipment.useable is UseableMelee useableMelee)
            {
                // Trigger swing visual for others via RPC
                var connections = m_Player.channel.GatherRemoteClientConnectionsWithinSphereExcludingOwner(transform.position, EffectManager.MEDIUM);
                if (s_UseableMelee_SendPlaySwing != null && s_UseableMelee_InvokeMethod != null)
                {
                    var sendPlaySwing = s_UseableMelee_SendPlaySwing.GetValue(null);
                    if (sendPlaySwing != null)
                    {
                        s_UseableMelee_InvokeMethod.Invoke(sendPlaySwing, new object[] { useableMelee.GetNetId(), ENetReliability.Unreliable, connections, ESwingMode.WEAK });
                    }
                }
                
                // Trigger swing on the server to handle internal state and visual for the bot
                if (s_UseableMelee_SwingMethod != null)
                {
                    try 
                    {
                        s_UseableMelee_SwingMethod.Invoke(useableMelee, null);
                    }
                    catch (Exception ex)
                    {
                        m_Logger.LogError($"Error invoking melee swing for bot {m_Player.name}: {ex.Message}");
                    }
                }
            }

            // Apply damage manually for bots as it's more reliable than simulation
            Vector3 lookDir = m_Player.look.aim.forward;
            float range = melee.range;
            if (range < 1.0f) range = 2.5f;

            // Use OverlapSphere for melee to be more forgiving
            int mask = RayMasks.DAMAGE_SERVER | RayMasks.PLAYER | RayMasks.ENEMY | (1 << 14) | (1 << 24);
            // Немного увеличиваем область поражения для ботов
            Collider[] hits = Physics.OverlapSphere(m_Player.look.aim.position + lookDir * (range * 0.4f), range * 0.7f, mask);

            if (m_Config.DebugLogging)
                m_Logger.LogInformation($"Bot {m_Player.name} melee OverlapSphere found {hits.Length} hits");

            foreach (var hit in hits)
            {
                if (hit == null || hit.transform == null) continue;
                
                // Пропускаем самого бота
                if (hit.transform.IsChildOf(m_Player.transform) || hit.transform == m_Player.transform) continue;

                float damageMultiplier = m_Profile.Weapon.DamageMultiplier;
                float baseDamage = m_Profile.AttackDamage * damageMultiplier;

                Player hitPlayer = DamageTool.getPlayer(hit.transform);
                if (hitPlayer != null && hitPlayer != m_Player)
                {
                    if (DamageTool.isPlayerAllowedToDamagePlayer(m_Player, hitPlayer))
                    {
                        if (m_Config.DebugLogging)
                            m_Logger.LogInformation($"Bot {m_Player.name} hitting player {hitPlayer.name} with melee for {baseDamage}");
                            
                        DamagePlayerParameters parameters = DamagePlayerParameters.make(hitPlayer, EDeathCause.MELEE, lookDir, melee.playerDamageMultiplier, ELimb.SPINE);
                        parameters.damage = baseDamage;
                        parameters.killer = m_Player.channel.owner.playerID.steamID;
                        parameters.respectArmor = true;
                        parameters.trackKill = true;
                        DamageTool.damagePlayer(parameters, out _);
                        break; // Only hit one target
                    }
                }
                
                Zombie hitZombie = DamageTool.getZombie(hit.transform);
                if (hitZombie == null) hitZombie = hit.transform.GetComponentInParent<Zombie>();
                
                if (hitZombie != null && !hitZombie.isDead)
                {
                    if (m_Config.DebugLogging)
                        m_Logger.LogInformation($"Bot {m_Player.name} hitting zombie with melee for {baseDamage}");

                    DamageZombieParameters parameters = new DamageZombieParameters(hitZombie, lookDir, baseDamage);
                    parameters.instigator = m_Player;
                    parameters.times = 1.0f;
                    parameters.limb = ELimb.SPINE;
                    parameters.respectArmor = true;
                    DamageTool.damageZombie(parameters, out _, out _);
                    break;
                }
            }
        }

        private void PerformShootRaycast(ItemGunAsset gun)
        {
            if (m_Player == null || m_Player.look == null) return;
            if (m_IsReloading) return;

            // Rate of fire synchronization
            if (Time.time < m_NextFireTime) return;

            float fireDelay = gun.fireDelay;
            if (fireDelay < 0.05f) fireDelay = 0.05f;

            m_ShotsFired++;

            // More realistic firing logic:
            // For automatic weapons, fire in bursts.
            // For semi/bolt/etc, fire single shots with appropriate delays.
            bool isAutomatic = gun.hasAuto;
            
            if (isAutomatic)
            {
                // Burst logic for automatic weapons
                if (m_ShotsFired >= UnityEngine.Random.Range(3, 7))
                {
                    m_ShotsFired = 0;
                    // Pause between bursts
                    m_NextFireTime = Time.time + (fireDelay * 2f) + UnityEngine.Random.Range(0.3f, 0.7f);
                }
                else
                {
                    m_NextFireTime = Time.time + fireDelay;
                }
            }
            else
            {
                // Single shot logic for semi/bolt/pump
                m_ShotsFired = 0;
                float extraDelay = UnityEngine.Random.Range(0.1f, 0.4f);
                m_NextFireTime = Time.time + fireDelay + extraDelay;
            }

            // Trigger shoot visual for others
            if (m_Player.equipment.useable is UseableGun useableGun)
            {
                var connections = m_Player.channel.GatherRemoteClientConnectionsWithinSphereExcludingOwner(transform.position, EffectManager.INSANE);
                if (s_UseableGun_SendPlayShoot != null && s_UseableGun_InvokeMethod != null)
                {
                    var sendPlayShoot = s_UseableGun_SendPlayShoot.GetValue(null);
                    if (sendPlayShoot != null)
                    {
                        s_UseableGun_InvokeMethod.Invoke(sendPlayShoot, new object[] { useableGun.GetNetId(), ENetReliability.Unreliable, connections });
                    }
                }
            }

            Vector3 lookDir = m_Player.look.aim.forward;

            // Apply accuracy
            float accuracy = m_Profile.Tactical.Accuracy;
            if (accuracy < 1.0f)
            {            
                float maxSpread = 5.0f; // Increased max spread for more realistic missing at low accuracy
                float currentSpread = (1.0f - accuracy) * maxSpread;
                if (currentSpread > 0)
                {                
                    Quaternion spreadRotation = Quaternion.Euler(
                        UnityEngine.Random.Range(-currentSpread, currentSpread),
                        UnityEngine.Random.Range(-currentSpread, currentSpread),
                        0
                    );
                    lookDir = spreadRotation * lookDir;
                }
            }

            float range = gun.range;
            if (range < 1) range = 200f;

            // Use DAMAGE_SERVER for raycasting to ensure we hit what the server sees.
            // DAMAGE_SERVER (404340736) includes: Barricade, Structure, Vehicle, Resource, Large, Medium, Small, Environment, Ground.
            // We EXPLICITLY add PLAYER (512), ENEMY (1024), ZOMBIE (16384) and LAYER 24 (16777216) to ensure hitboxes are detected.
            int shootMask = RayMasks.DAMAGE_SERVER | RayMasks.PLAYER | RayMasks.ENEMY | (1 << 14) | (1 << 24);
            
            // Use RaycastAll to find the first target that is NOT the bot itself.
            // This is more robust than a simple offset because it handles cases where the bot
            // might have large colliders or be looking through its own geometry.
            RaycastHit[] hits = Physics.RaycastAll(new Ray(m_Player.look.aim.position, lookDir), range, shootMask);
            
            if (m_Config.DebugLogging && m_IsTargetingZombie)
            {
                m_Logger.LogInformation($"Bot {m_Player.name} shooting at zombie, hits: {hits.Length}");
            }

            RaycastInfo raycastInfo = default;

            if (hits.Length > 0)
            {            
                // Sort hits by distance
                Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

                foreach (var hit in hits)
                {                
                    if (hit.transform == null) continue;

                    // Check if this hit belongs to the bot itself
                    if (hit.transform.IsChildOf(m_Player.transform) || hit.transform == m_Player.transform)
                    {                    
                        continue;
                    }

                    // Found a valid hit that is not the bot
                    raycastInfo = new RaycastInfo(hit);
                    raycastInfo.direction = lookDir;
                    raycastInfo.limb = ELimb.SPINE;

                    // Skip hits that are actually the bot itself (just in case RaycastAll misses some children)
                    if (raycastInfo.player == m_Player) continue;

                    // Manual processing similar to DamageTool.raycast but more robust
                    if (raycastInfo.transform != null && raycastInfo.transform.CompareTag("Barricade"))
                    {
                        if (s_DamageTool_GetBarricadeRoot != null) 
                        {
                            var root = s_DamageTool_GetBarricadeRoot.Invoke(null, new object[] { raycastInfo.transform });
                            if (root != null) raycastInfo.transform = (Transform)root;
                        }
                    }
                    else if (raycastInfo.transform != null && raycastInfo.transform.CompareTag("Structure"))
                    {
                        if (s_DamageTool_GetStructureRoot != null)
                        {
                            var root = s_DamageTool_GetStructureRoot.Invoke(null, new object[] { raycastInfo.transform });
                            if (root != null) raycastInfo.transform = (Transform)root;
                        }
                    }
                    else if (raycastInfo.transform != null && raycastInfo.transform.CompareTag("Resource"))
                    {
                        if (s_DamageTool_GetResourceRoot != null)
                        {
                            var root = s_DamageTool_GetResourceRoot.Invoke(null, new object[] { raycastInfo.transform });
                            if (root != null) raycastInfo.transform = (Transform)root;
                        }
                    }
                    
                    // Try to get components directly instead of relying solely on tags
                    if (raycastInfo.transform != null)
                    {
                        Player hitPlayer = DamageTool.getPlayer(raycastInfo.transform);
                        if (hitPlayer != null)
                        {
                            raycastInfo.player = hitPlayer;
                            raycastInfo.limb = DamageTool.getLimb(raycastInfo.transform);
                        }
                        else
                        {
                            Zombie hitZombie = DamageTool.getZombie(raycastInfo.transform);
                            if (hitZombie == null)
                            {
                                // Дополнительная проверка, если DamageTool.getZombie не сработал
                                hitZombie = raycastInfo.transform.GetComponentInParent<Zombie>();
                            }

                            if (hitZombie != null)
                            {
                                raycastInfo.zombie = hitZombie;
                                raycastInfo.limb = DamageTool.getLimb(raycastInfo.transform);
                            }
                            else
                            {
                                Animal hitAnimal = DamageTool.getAnimal(raycastInfo.transform);
                                if (hitAnimal != null)
                                {
                                    raycastInfo.animal = hitAnimal;
                                    raycastInfo.limb = DamageTool.getLimb(raycastInfo.transform);
                                }
                                else if (raycastInfo.transform.CompareTag("Vehicle"))
                                {
                                    raycastInfo.vehicle = DamageTool.getVehicle(raycastInfo.transform);
                                }
                            }
                        }
                    }

                    raycastInfo.materialName = PhysicsTool.GetMaterialName(hit);
                    break;
                }
            }

            // Force visual shooting on the gun itself
            if (m_Player.equipment != null && m_Player.equipment.useable is UseableGun uGun)
            {
                // Force simulation of fire for visuals
                if (s_UseableGun_FireMethod != null)
                {
                    try {
                        s_UseableGun_FireMethod.Invoke(uGun, null);
                    } catch (Exception) {
                        // This might happen if ammo is still 0 despite checks
                    }
                }
                
                // Set isFired to true and reset busy timer to ensure continuous shooting visuals
                var isFiredField = typeof(UseableGun).GetField("isFired", BindingFlags.Instance | BindingFlags.NonPublic);
                if (isFiredField != null) isFiredField.SetValue(uGun, true);
                
                var lastFireField = typeof(UseableGun).GetField("lastFire", BindingFlags.Instance | BindingFlags.NonPublic);
                if (lastFireField != null) lastFireField.SetValue(uGun, m_SimulationFrame);
                
                var lastShotField = typeof(UseableGun).GetField("lastShot", BindingFlags.Instance | BindingFlags.NonPublic);
                if (lastShotField != null) lastShotField.SetValue(uGun, Time.realtimeSinceStartup);
            }

            if (raycastInfo != null && raycastInfo.transform != null)
            {
                // Direct damage application
                float damageMultiplier = m_Profile.Weapon.DamageMultiplier;
                float baseDamage = m_Profile.AttackDamage * damageMultiplier;

                if (raycastInfo.player != null && m_Player.channel.owner != null)
                {
                    // Check if we are allowed to damage this player (respect PvP and groups)
                    if (DamageTool.isPlayerAllowedToDamagePlayer(m_Player, raycastInfo.player))
                    {
                        DamagePlayerParameters parameters = DamagePlayerParameters.make(raycastInfo.player, EDeathCause.GUN, lookDir, gun.playerDamageMultiplier, raycastInfo.limb);
                        parameters.damage = baseDamage;
                        parameters.killer = m_Player.channel.owner.playerID.steamID;
                        parameters.respectArmor = true;
                        parameters.applyGlobalArmorMultiplier = true;
                        parameters.trackKill = true;
                        
                        DamageTool.damagePlayer(parameters, out _);
                    }
                }
                else if (raycastInfo.zombie != null)
                {
                    if (m_Config.DebugLogging)
                        m_Logger.LogInformation($"Bot {m_Player.name} hitting zombie {raycastInfo.zombie.gameObject.name} for {baseDamage} damage");
                    DamageZombieParameters parameters = new DamageZombieParameters(raycastInfo.zombie, lookDir, baseDamage);
                    parameters.instigator = m_Player;
                    parameters.limb = raycastInfo.limb;
                    parameters.respectArmor = true;
                    parameters.allowBackstab = true;
                    parameters.applyGlobalArmorMultiplier = true;
                    parameters.times = 1.0f; // Устанавливаем множитель времени
                    
                    DamageTool.damageZombie(parameters, out _, out _);
                }
                else if (raycastInfo.animal != null)
                {
                    DamageAnimalParameters parameters = DamageAnimalParameters.make(raycastInfo.animal, lookDir, gun.animalDamageMultiplier, raycastInfo.limb);
                    parameters.damage = baseDamage;
                    parameters.instigator = m_Player;
                    DamageTool.damageAnimal(parameters, out _, out _);
                }
                else if (raycastInfo.transform.CompareTag("Barricade") && m_Player.channel.owner != null)
                {
                    DamageTool.damage(raycastInfo.transform, false, gun.barricadeDamage * damageMultiplier, 1.0f, out _, m_Player.channel.owner.playerID.steamID, EDamageOrigin.Useable_Gun);
                }
                else if (raycastInfo.transform.CompareTag("Structure") && m_Player.channel.owner != null)
                {
                    DamageTool.damage(raycastInfo.transform, false, lookDir, gun.structureDamage * damageMultiplier, 1.0f, out _, m_Player.channel.owner.playerID.steamID, EDamageOrigin.Useable_Gun);
                }
                else if (raycastInfo.vehicle != null && m_Player.channel.owner != null)
                {
                    DamageTool.damage(raycastInfo.vehicle, false, raycastInfo.point, false, gun.vehicleDamage * damageMultiplier, 1.0f, true, out _, m_Player.channel.owner.playerID.steamID, EDamageOrigin.Useable_Gun);
                }
                else if (m_Player.channel.owner != null)
                {
                    // Fallback generic damage for objects, etc.
                    DamageTool.damage(raycastInfo.transform, lookDir, raycastInfo.section, gun.objectDamage * damageMultiplier, 1.0f, out _, out _, m_Player.channel.owner.playerID.steamID, EDamageOrigin.Useable_Gun);
                }

                // ServerSpawnBulletImpact for all clients
                if (s_DamageTool_ServerSpawnBulletImpact != null && m_Player.channel.owner != null && raycastInfo.collider != null)
                {
                    var connections = Provider.GatherClientConnectionsWithinSphere(raycastInfo.point, EffectManager.SMALL);
                    s_DamageTool_ServerSpawnBulletImpact.Invoke(null, new object[] { raycastInfo.point, raycastInfo.normal, raycastInfo.materialName, raycastInfo.collider.transform, m_Player.channel.owner, connections });
                }
            }
        }

        private bool HasLineOfSight(Vector3 targetPos)
        {
            if (m_Player == null || m_Player.look == null) return false;

            // Start ray slightly ahead to avoid self-hits, but not too far
            Vector3 startPos = m_Player.look.aim.position + m_Player.look.aim.forward * 0.2f; // Уменьшил отступ
            Vector3 direction = targetPos - startPos;
            float distance = direction.magnitude;

            // Используем маску, которая включает всё, что должно блокировать зрение
            // Добавляем слой 24, чтобы зрение могло "попадать" в зомби и мы могли их фильтровать
            int mask = RayMasks.DAMAGE_SERVER | RayMasks.BLOCK_COLLISION | (1 << 24);
            RaycastHit[] hits = Physics.RaycastAll(new Ray(startPos, direction), distance + 0.5f, mask); // Добавим небольшой запас

            if (hits == null || hits.Length == 0) return true;

            Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

            foreach (var hit in hits)
            {
                if (hit.transform == null) continue;

                // Пропускаем самого бота
                if (hit.transform.IsChildOf(m_Player.transform) || hit.transform == m_Player.transform) continue;

                // Если мы попали в Zombie или Player, и это наша цель (или любой зомби/игрок в конце луча)
                if (hit.transform.GetComponentInParent<Zombie>() != null || hit.transform.GetComponentInParent<Player>() != null)
                {
                    // Если мы видим цель, значит LoS есть. Мы можем просто вернуть true
                    return true;
                }

                // Всё остальное (стены, земля, деревья) блокирует обзор
                return false;
            }

            return true;
        }

        private void FindTarget()
        {
            // Проверка: жив ли игрок и на сервере ли он
            if (m_Target != null)
            {
                if (m_Target.life.isDead || !Provider.clients.Contains(m_Target.channel.owner))
                {
                    m_Target = null;
                }
            }

            // Если цель уже есть, жива и в радиусе (с запасом), не ищем новую каждый раз
            if (m_Target != null)
            {
                float currentDist = Vector3.Distance(transform.position, m_Target.transform.position);
                if (currentDist < m_Profile.DetectionRange * 1.2f)
                {
                    return; 
                }
            }

            float closestDistance = m_Profile.DetectionRange;
            Player? closestPlayer = null;

            foreach (var client in Provider.clients)
            {
                if (client == null || client.player == null || client.player == m_Player || client.player.life.isDead) continue;
                
                // Не атакуем членов своей группы (ботов того же типа)
                if (client.player.quests.isMemberOfSameGroupAs(m_Player)) continue;

                float distance = Vector3.Distance(transform.position, client.player.transform.position);
                if (distance < closestDistance)
                {
                    // Для ПЕРВИЧНОГО обнаружения обязательна прямая видимость
                    Vector3 targetPos = client.player.look != null ? client.player.look.aim.position : client.player.transform.position + Vector3.up * 1.5f;
                    if (HasLineOfSight(targetPos))
                    {
                        closestDistance = distance;
                        closestPlayer = client.player;
                    }
                }
            }
            
            if (closestPlayer != null)
            {
                m_Target = closestPlayer;
            }
        }

        private async UniTaskVoid EquipWeapon()
        {
            if (m_IsEquipping) return;
            m_IsEquipping = true;

            try
            {
                // Уменьшаем задержку, 1.5 сек это слишком много для каждого вызова
                await UniTask.Delay(500);
                if (m_Player == null || m_Profile.Weapon.ItemID == 0) return;

                if (m_Config.DebugLogging)
                    m_Logger.LogInformation($"Bot {m_Player.name} attempting to equip primary weapon {m_Profile.Weapon.ItemID}");

                // Проверяем, есть ли уже это оружие
                bool hasWeapon = false;
                byte foundPage = 0;
                byte foundX = 0;
                byte foundY = 0;

                for (byte page = 0; page < PlayerInventory.PAGES; page++)
                {
                    var items = m_Player.inventory.items[page];
                    if (items == null) continue;
                    for (byte i = 0; i < items.getItemCount(); i++)
                    {
                        var jar = items.getItem(i);
                        if (jar != null && jar.item.id == m_Profile.Weapon.ItemID)
                        {
                            hasWeapon = true;
                            foundPage = page;
                            foundX = jar.x;
                            foundY = jar.y;
                            break;
                        }
                    }
                    if (hasWeapon) break;
                }

                if (!hasWeapon)
                {
                    if (m_Config.DebugLogging)
                        m_Logger.LogInformation($"Bot {m_Player.name} weapon {m_Profile.Weapon.ItemID} not found in inventory, adding it.");

                    Item weaponItem = new Item(m_Profile.Weapon.ItemID, true);
                    m_Player.inventory.tryAddItem(weaponItem, true);

                    if (m_Profile.Weapon.AmmoID != 0)
                    {
                        for (int i = 0; i < 3; i++)
                        {
                            m_Player.inventory.tryAddItem(new Item(m_Profile.Weapon.AmmoID, true), true);
                        }
                    }

                    await UniTask.Delay(200);
                    m_Player.inventory.sendStorage();
                    
                    // Ищем заново после добавления
                    for (byte page = 0; page < PlayerInventory.PAGES; page++)
                    {
                        var items = m_Player.inventory.items[page];
                        if (items == null) continue;
                        for (byte i = 0; i < items.getItemCount(); i++)
                        {
                            var jar = items.getItem(i);
                            if (jar != null && jar.item.id == m_Profile.Weapon.ItemID)
                            {
                                foundPage = page;
                                foundX = jar.x;
                                foundY = jar.y;
                                hasWeapon = true;
                                break;
                            }
                        }
                        if (hasWeapon) break;
                    }
                }

                if (hasWeapon)
                {
                    // Если уже экипировано это же оружие, ничего не делаем
                    if (m_Player.equipment.itemID == m_Profile.Weapon.ItemID)
                    {
                        return;
                    }

                    m_Player.equipment.ServerEquip(foundPage, foundX, foundY);
                    
                    // Set equipping delay based on item asset
                    float equipDelay = 1.0f;
                    if (m_Player.equipment.asset != null)
                    {
                        equipDelay = m_Player.animator.GetAnimationLength("Equip");
                        if (equipDelay < 0.1f) equipDelay = 1.0f;
                    }
                    m_EquipFinishedTime = Time.time + equipDelay + 0.2f;
                }
            }
            finally
            {
                m_IsEquipping = false;
            }
        }

        private void AddPhysicalCollider()
        {
            GameObject colliderObj = new GameObject("PhysicalCollider");
            colliderObj.transform.SetParent(transform);
            colliderObj.transform.localPosition = Vector3.up * 0.9f;
            colliderObj.layer = 10;

            CapsuleCollider col = colliderObj.AddComponent<CapsuleCollider>();
            col.radius = 0.6f;
            col.height = 1.8f;
            col.direction = 1;

            CharacterController mainController = GetComponent<CharacterController>();
            if (mainController != null)
            {
                Physics.IgnoreCollision(mainController, col);
            }
        }

        private void SyncAppearance()
        {
            if (m_Player.clothing == null) return;

            m_Player.clothing.updateClothes(
                (ushort)m_Profile.Clothing.Shirt, 100, new byte[0],
                (ushort)m_Profile.Clothing.Pants, 100, new byte[0],
                (ushort)m_Profile.Clothing.Hat, 100, new byte[0],
                (ushort)m_Profile.Clothing.Backpack, 100, new byte[0],
                (ushort)m_Profile.Clothing.Vest, 100, new byte[0],
                (ushort)m_Profile.Clothing.Mask, 100, new byte[0],
                (ushort)m_Profile.Clothing.Glasses, 100, new byte[0]
            );
        }

        private void OnLifeUpdated(bool isDead)
        {
            if (isDead)
            {
                Invoke(nameof(DelayedRemove), 10f);
            }
        }

        private void DelayedRemove()
        {
            m_Manager?.RemoveBot(m_Player);
            Destroy(gameObject);
        }
    }
}