using SDG.Unturned;
using UnityEngine;

namespace GlobalStalkerZombie.Components
{
    public class FreeRoamZombieMovement : MonoBehaviour, IUnturnedPathfindingMovementComponentInterface
    {
        public bool CanMove { get; set; } = true;
        public bool CanTurn { get; set; } = true;
        public bool CanSearch { get; set; } = true;
        public float Speed { get; set; } = 6.0f;
        public Transform? TargetTransform { get; set; }
        public Vector3 TargetDirection { get; set; }

        private CharacterController? m_Controller;
        private float m_VerticalVelocity;

        private void Awake()
        {
            m_Controller = GetComponent<CharacterController>();
        }

        public void Move(float deltaTime)
        {
            // Defensive checks: ensure component and controller are valid
            if (!enabled)
                return;

            if (m_Controller == null)
            {
                m_Controller = GetComponent<CharacterController>();
            }

            if (m_Controller == null)
                return;

            Transform? targetT = TargetTransform;
            if (targetT == null || !targetT)
                return;

            // Horizontal direction to target
            Vector3 flatToTarget = targetT.position - transform.position;
            flatToTarget.y = 0f;

            Vector3 desiredDir = flatToTarget.sqrMagnitude > 0.001f
                ? flatToTarget.normalized
                : transform.forward;

            if (!CanMove)
            {
                // When zombie attacks player or barricade, Zombie.cs sets CanMove = false, CanTurn = false and specifies TargetDirection
                if (!CanTurn && TargetDirection.sqrMagnitude > 0.001f)
                {
                    RotateTowards(TargetDirection, deltaTime);
                }
                ApplyGravityOnly(deltaTime);
                return;
            }

            // Obstacle avoidance (3 rays: forward, -40°, +40°)
            Vector3 moveDir = ComputeObstacleAvoidanceDirection(desiredDir);

            if (CanTurn)
            {
                TargetDirection = moveDir;
                RotateTowards(moveDir, deltaTime);
            }
            else if (TargetDirection.sqrMagnitude > 0.001f)
            {
                RotateTowards(TargetDirection, deltaTime);
            }

            // Gravity & slope climbing
            if (m_Controller.isGrounded)
            {
                m_VerticalVelocity = -2f;
            }
            else
            {
                m_VerticalVelocity += Physics.gravity.y * 2f * deltaTime;
                m_VerticalVelocity = Mathf.Max(m_VerticalVelocity, -30f);
            }

            Vector3 velocity = moveDir * Speed;
            velocity.y = m_VerticalVelocity;
            m_Controller.Move(velocity * deltaTime);

            // Terrain fall-through protection
            float groundY = LevelGround.getHeight(transform.position);
            if (transform.position.y < groundY - 0.5f)
            {
                Vector3 fixedPos = transform.position;
                fixedPos.y = groundY + 0.1f;
                transform.position = fixedPos;
            }
        }

        private void RotateTowards(Vector3 dir, float deltaTime)
        {
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) return;
            float targetYaw = (Mathf.Rad2Deg * -Mathf.Atan2(dir.z, dir.x)) + 90f;
            float currentYaw = transform.rotation.eulerAngles.y;
            currentYaw = Mathf.MoveTowardsAngle(currentYaw, targetYaw, 720f * deltaTime);
            transform.rotation = Quaternion.Euler(0f, currentYaw, 0f);
        }

        private void ApplyGravityOnly(float deltaTime)
        {
            if (m_Controller == null) return;
            Vector3 grav = new Vector3(0f, Physics.gravity.y * 2f * deltaTime, 0f);
            m_Controller.Move(grav);
        }

        private Vector3 ComputeObstacleAvoidanceDirection(Vector3 desiredDir)
        {
            Vector3 origin = transform.position + Vector3.up * 0.9f;
            const float checkDist = 1.6f;
            int mask = RayMasks.BLOCK_COLLISION;

            if (!Physics.Raycast(origin, desiredDir, checkDist, mask))
                return desiredDir;

            Vector3 leftDir = Quaternion.Euler(0f, -40f, 0f) * desiredDir;
            bool leftBlocked = Physics.Raycast(origin, leftDir, checkDist, mask);

            Vector3 rightDir = Quaternion.Euler(0f, 40f, 0f) * desiredDir;
            bool rightBlocked = Physics.Raycast(origin, rightDir, checkDist, mask);

            if (!leftBlocked && rightBlocked) return leftDir;
            if (!rightBlocked && leftBlocked) return rightDir;
            if (!leftBlocked) return leftDir;

            // If boxed in from front and both sides, proceed directly so vanilla isStuck + findTargetWhileStuck handles it (e.g. break barricade/structure)
            return desiredDir;
        }
    }
}
