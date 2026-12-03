using System;
using GlobalStalkerZombie.Services;
using SDG.Unturned;
using Steamworks;
using UnityEngine;

namespace GlobalStalkerZombie.Components
{
    public class StalkerZombieComponent : MonoBehaviour
    {
        public Zombie? Zombie { get; private set; }
        public CSteamID TargetSteamId { get; private set; }
        public bool IsActive { get; private set; }
        public bool IsBoss { get; private set; }
        public IUnturnedPathfindingMovementComponentInterface? OriginalSeeker { get; private set; }

        public float AlertInterval { get; set; } = 0.5f;
        public bool AutoTeleportEnabled { get; set; } = true;
        public float AutoTeleportDistance { get; set; } = 250.0f;

        private float m_Timer;

        public void Initialize(
            Zombie zombie,
            CSteamID targetSteamId,
            IUnturnedPathfindingMovementComponentInterface? originalSeeker,
            float alertInterval = 0.5f,
            bool autoTeleportEnabled = true,
            float autoTeleportDistance = 250.0f,
            bool isBoss = false)
        {
            Zombie = zombie;
            TargetSteamId = targetSteamId;
            OriginalSeeker = originalSeeker;
            AlertInterval = alertInterval;
            AutoTeleportEnabled = autoTeleportEnabled;
            AutoTeleportDistance = autoTeleportDistance;
            IsBoss = isBoss;
            IsActive = true;
            m_Timer = 0f;
        }

        private void Update()
        {
            if (!IsActive || Zombie == null)
                return;

            if (Zombie.isDead)
            {
                IsActive = false;
                StalkerZombieManager.Instance?.OnStalkerDied(this);
                return;
            }

            m_Timer += Time.deltaTime;
            if (m_Timer < AlertInterval)
                return;

            m_Timer = 0f;

            Player? targetPlayer = PlayerTool.getPlayer(TargetSteamId);
            if (targetPlayer == null || targetPlayer.life == null || targetPlayer.life.isDead)
            {
                return;
            }

            // Keep target position directly updated
            Transform? targetTransform = StalkerReflectionCache.GetZombieTarget(Zombie);
            if (targetTransform != null)
            {
                targetTransform.position = targetPlayer.transform.position;
            }

            // Ensure zombie keeps hunting the target player
            Player? currentTarget = StalkerReflectionCache.GetZombiePlayer(Zombie);
            if (currentTarget != targetPlayer || !Zombie.isHunting)
            {
                Zombie.alert(targetPlayer);
                StalkerReflectionCache.SetZombieTicking(Zombie, true);
            }

            // Auto-catchup if player got too far (e.g. driving across the map in a fast car)
            if (AutoTeleportEnabled && AutoTeleportDistance > 0f)
            {
                float sqrDist = (targetPlayer.transform.position - transform.position).sqrMagnitude;
                if (sqrDist > AutoTeleportDistance * AutoTeleportDistance)
                {
                    TeleportBehindPlayer(targetPlayer, 25f);
                }
            }
        }

        public void TeleportBehindPlayer(Player player, float distanceBehind)
        {
            if (Zombie == null) return;

            Vector3 flatForward = player.transform.forward;
            flatForward.y = 0f;
            if (flatForward.sqrMagnitude < 0.001f) flatForward = Vector3.forward;
            else flatForward.Normalize();

            Vector3 newPos = player.transform.position - (flatForward * distanceBehind);
            float groundY = LevelGround.getHeight(newPos);
            newPos.y = groundY + 0.2f;

            var cc = GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            transform.position = newPos;
            if (cc != null) cc.enabled = true;

            Zombie.isUpdated = true;
            if (ZombieManager.regions != null && Zombie.bound < ZombieManager.regions.Length)
            {
                ZombieManager.regions[Zombie.bound].updates++;
            }
        }

        public void Cleanup()
        {
            IsActive = false;

            // Do NOT call Destroy() on FreeRoamZombieMovement because if this zombie is
            // reused in the same frame, Unity's pending destruction will cause NRE in get_transform!
            var freeRoam = GetComponent<FreeRoamZombieMovement>();
            if (freeRoam != null)
            {
                freeRoam.enabled = false;
            }

            if (OriginalSeeker != null && Zombie != null)
            {
                if (OriginalSeeker is Behaviour b)
                {
                    b.enabled = true;
                }
                StalkerReflectionCache.SetZombieSeeker(Zombie, OriginalSeeker);
            }
        }

        private void OnDestroy()
        {
            Cleanup();
        }
    }
}
