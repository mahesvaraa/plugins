using SDG.Unturned;
using UnityEngine;
using System.Reflection;

namespace JumpingZombies.Components
{
    public class ZombieJumpComponent : MonoBehaviour
    {
        private Zombie m_Zombie;
        private CharacterController m_Controller;
        private MonoBehaviour m_Seeker;
        private FieldInfo m_CanMoveField;
        
        private bool m_IsJumping;
        private Vector3 m_JumpVelocity;
        private float m_LastJumpTime;
        private Vector3 m_LastPosition;
        private float m_StuckTimer;
        private bool m_IsOnStructure;
        
        // Parameters
        private const float JumpForce = 11f; // Initial vertical impulse
        private const float JumpGravity = 28f; // Gravity while jumping
        private const float NormalGravity = 15f; // Safer gravity for normal movement
        private const float JumpCooldown = 1.0f; 
        private const float StuckThreshold = 0.05f;
        private const float StuckJumpDelay = 0.5f;
        private const float JumpForwardSpeed = 5.5f; 
        private const float ObstacleCheckDistance = 2.0f; 
        private const float MaxJumpableHeight = 2.0f;

        // Layers: STRUCTURE | BARRICADE | ENVIRONMENT | LARGE | MEDIUM
        private const int SOLID_LAYERS = 268435456 | 134217728 | 524288 | 32768 | 65536;

        public void Awake()
        {
            m_Zombie = GetComponent<Zombie>();
            m_Controller = GetComponent<CharacterController>();
            // Use reflection for LegacyAIPath
            m_Seeker = GetComponent("LegacyAIPath") as MonoBehaviour;
            if (m_Seeker != null)
            {
                m_CanMoveField = m_Seeker.GetType().GetField("canMove");
            }
            m_LastPosition = transform.position;
        }

        public void Update()
        {
            if (m_Zombie == null || m_Zombie.isDead || m_Controller == null)
            {
                return;
            }

            // Update surface status
            m_IsOnStructure = IsOnStructure();

            // Force overlap recovery and other safety settings
            if (m_Controller.enableOverlapRecovery == false)
            {
                m_Controller.enableOverlapRecovery = true;
            }

            if (m_IsJumping)
            {
                HandleAirborne();
            }
            else
            {
                HandleNormal();
            }

            m_LastPosition = transform.position;
        }

        private void HandleNormal()
        {
            // If we are on a structure, we might need to take over movement 
            // because LegacyAIPath might not have a path there or its gravity is too strong
            bool shouldTakeOver = m_IsOnStructure;

            if (shouldTakeOver)
            {
                SetSeekerCanMove(false);
                ApplyCustomMovement();
            }
            else
            {
                // Normal navmesh movement
                if (!m_Controller.isGrounded && m_Zombie.isMoving)
                {
                    m_IsJumping = true;
                    m_JumpVelocity = Vector3.zero;
                    return;
                }
                
                SetSeekerCanMove(true);
                HandleGrounded();
            }
        }

        private void ApplyCustomMovement()
        {
            Vector3 moveVector = Vector3.zero;

            // 1. Apply custom gravity (safer than LegacyAIPath's 2x gravity)
            if (!m_Controller.isGrounded)
            {
                m_JumpVelocity.y -= NormalGravity * Time.deltaTime;
            }
            else
            {
                // Small downward force to stay grounded but not tunnel
                m_JumpVelocity.y = -2f;
            }

            // 2. Horizontal movement towards player if hunting
            if (m_Zombie.isHunting && m_Zombie.player != null)
            {
                Vector3 dirToPlayer = (m_Zombie.player.transform.position - transform.position).normalized;
                dirToPlayer.y = 0;
                
                float speed = 3f; // Default zombie speed
                // Try to get actual speed from seeker if possible
                if (m_Seeker != null)
                {
                    var speedField = m_Seeker.GetType().GetField("speed");
                    if (speedField != null) speed = (float)speedField.GetValue(m_Seeker);
                }

                moveVector = dirToPlayer * speed;
                
                // Rotate towards player
                if (dirToPlayer != Vector3.zero)
                {
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dirToPlayer), 5f * Time.deltaTime);
                }
            }

            moveVector.y = m_JumpVelocity.y;
            m_Controller.Move(moveVector * Time.deltaTime);

            // Still check for jumps while on roofs!
            if (Time.time - m_LastJumpTime >= JumpCooldown && ShouldJump())
            {
                StartJump();
            }
        }

        private bool IsOnStructure()
        {
            // Raycast down to see what we are standing on
            // We use a slightly longer ray to detect it even if we are slightly jittering
            return Physics.Raycast(transform.position + Vector3.up * 0.1f, Vector3.down, 0.5f, SOLID_LAYERS);
        }

        private void SetSeekerCanMove(bool active)
        {
            if (m_Seeker != null)
            {
                // Use reflection to control LegacyAIPath
                // We need to disable both movement and turning to prevent conflict
                var type = m_Seeker.GetType();
                
                var moveField = type.GetField("canMove");
                if (moveField != null)
                {
                    moveField.SetValue(m_Seeker, active);
                }

                var turnField = type.GetField("canTurn");
                if (turnField != null)
                {
                    turnField.SetValue(m_Seeker, active);
                }
            }
        }

        private bool GetSeekerCanMove()
        {
            if (m_Seeker != null && m_CanMoveField != null)
            {
                return (bool)m_CanMoveField.GetValue(m_Seeker);
            }
            return true;
        }

        private void HandleGrounded()
        {
            // Ensure seeker can move if we are not jumping
            if (m_Seeker != null && !GetSeekerCanMove())
            {
                SetSeekerCanMove(true);
            }

            if (Time.time - m_LastJumpTime < JumpCooldown)
            {
                return;
            }

            if (ShouldJump())
            {
                StartJump();
            }
            else
            {
                // Stuck detection
                if (m_Zombie.isMoving) // Zombie wants to move
                {
                    float moveDistSq = (transform.position - m_LastPosition).sqrMagnitude;
                    if (moveDistSq < StuckThreshold * StuckThreshold)
                    {
                        m_StuckTimer += Time.deltaTime;
                        if (m_StuckTimer > StuckJumpDelay)
                        {
                            StartJump();
                            m_StuckTimer = 0;
                        }
                    }
                    else
                    {
                        m_StuckTimer = 0;
                    }
                }
            }
        }

        private void HandleAirborne()
        {
            // Disable seeker movement so we control the character
            SetSeekerCanMove(false);

            // Apply gravity
            m_JumpVelocity.y -= JumpGravity * Time.deltaTime;

            // Move and catch collision flags
            CollisionFlags flags = m_Controller.Move(m_JumpVelocity * Time.deltaTime);

            // If we hit something above, stop vertical momentum
            if ((flags & CollisionFlags.Above) != 0 && m_JumpVelocity.y > 0)
            {
                m_JumpVelocity.y = 0;
            }

            // EXTRA CEILING CHECK: Use CapsuleCast for much more reliable detection
            if (m_JumpVelocity.y > 0 && IsCeilingAbove())
            {
                m_JumpVelocity.y = 0;

                // If we are REALLY stuck in a ceiling, try to move down a bit
                m_Controller.Move(Vector3.down * 0.1f);
            }

            // Rotate towards target if we have one
            if (m_Zombie.player != null)
            {
                Vector3 direction = (m_Zombie.player.transform.position - transform.position).normalized;
                direction.y = 0;
                if (direction != Vector3.zero)
                {
                    Quaternion targetRotation = Quaternion.LookRotation(direction);
                    transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, 5f * Time.deltaTime);
                }
            }

            // Land detection: check flags or grounded state
            // Also check if we are falling and hit something below
            if (((flags & CollisionFlags.Below) != 0 || m_Controller.isGrounded) && m_JumpVelocity.y <= 0)
            {
                Land();
            }
            
            // Safety check: if we somehow fall below the map or something, stop jumping
            if (transform.position.y < -50f)
            {
                Land();
            }
        }

        private void StartJump()
        {
            if (m_IsJumping || !m_Controller.isGrounded) return;

            // Double check ceiling before jumping
            if (IsCeilingAbove()) return;

            m_IsJumping = true;
            m_LastJumpTime = Time.time;
            
            // Disable seeker immediately
            SetSeekerCanMove(false);

            // Calculate jump direction
            Vector3 forwardDir = transform.forward;
            if (m_Zombie.player != null)
            {
                Vector3 dirToPlayer = (m_Zombie.player.transform.position - transform.position).normalized;
                dirToPlayer.y = 0;
                forwardDir = dirToPlayer;
            }

            // Snap rotation to jump direction immediately to prevent collider weirdness
            if (forwardDir != Vector3.zero)
            {
                transform.rotation = Quaternion.LookRotation(forwardDir);
            }

            // Apply forces
            m_JumpVelocity = forwardDir * JumpForwardSpeed;
            m_JumpVelocity.y = JumpForce;
            
            // Initial move to get off ground
            m_Controller.Move(Vector3.up * 0.1f);
        }

        private void Land()
        {
            m_IsJumping = false;
            m_JumpVelocity = Vector3.zero;
            
            SetSeekerCanMove(true);
        }

        private bool ShouldJump()
        {
            // 0. Check for ceiling
            if (IsCeilingAbove())
            {
                return false;
            }

            // 1. Target is unreachable (higher up)
            if (m_Zombie.player != null)
            {
                float verticalDiff = m_Zombie.player.transform.position.y - transform.position.y;
                float distSq = (m_Zombie.player.transform.position - transform.position).sqrMagnitude;

                // If player is significantly higher and close enough
                if (verticalDiff > 1.5f && distSq < 100f)
                {
                    return true;
                }
            }
            
            // 2. Obstacle detection
            if (CheckForLowObstacle())
            {
                return true;
            }

            // 3. Random jump while chasing
            if (m_Zombie.isHunting && Random.value < 0.005f)
            {
                return true;
            }

            return false;
        }

        private bool IsCeilingAbove()
        {
            // Use CapsuleCast to simulate the zombie's body moving up
            // This is much more reliable than a single ray
            float radius = m_Controller.radius * 0.9f;
            float height = m_Controller.height;
            Vector3 center = transform.position + m_Controller.center;
            
            // Point 1 (bottom) and Point 2 (top) of the capsule
            Vector3 point1 = center + Vector3.down * (height * 0.5f - radius);
            Vector3 point2 = center + Vector3.up * (height * 0.5f - radius);
            
            // Cast upwards
            float castDistance = 1.5f;
            int mask = 473546752; // RayMasks.BLOCK_COLLISION

            if (Physics.CapsuleCast(point1, point2, radius, Vector3.up, castDistance, mask))
            {
                return true;
            }

            // Also check a bit forward in jump direction
            Vector3 checkDir = transform.forward;
            if (m_Zombie.player != null)
            {
                checkDir = (m_Zombie.player.transform.position - transform.position).normalized;
                checkDir.y = 0;
            }
            
            if (checkDir != Vector3.zero)
            {
                Vector3 diagonalDir = (Vector3.up + checkDir).normalized;
                if (Physics.CapsuleCast(point1, point2, radius, diagonalDir, castDistance, mask))
                {
                    return true;
                }
            }

            return false;
        }

        private bool CheckForLowObstacle()
        {
            // Use CapsuleCast for obstacle detection as well
            Vector3 checkDirection = transform.forward;
            if (m_Zombie.player != null)
            {
                Vector3 dirToPlayer = (m_Zombie.player.transform.position - transform.position).normalized;
                dirToPlayer.y = 0;
                if (Vector3.Dot(transform.forward, dirToPlayer) > 0.7f)
                {
                    checkDirection = dirToPlayer;
                }
            }

            float radius = m_Controller.radius * 0.8f;
            float height = m_Controller.height;
            Vector3 center = transform.position + m_Controller.center;
            
            // We want to check if there is an obstacle at knee/waist level, 
            // but nothing at head level (so we can jump over it)
            
            // 1. Check if there is SOMETHING in front of us
            Vector3 point1 = center + Vector3.down * (height * 0.5f - radius);
            Vector3 point2 = center + Vector3.up * (height * 0.5f - radius);
            
            if (Physics.CapsuleCast(point1, point2, radius, checkDirection, ObstacleCheckDistance, 473546752))
            {
                // Something is there. Now check if it's "low" enough to jump over.
                // We do this by checking if a capsule cast at jump height is clear.
                Vector3 jumpPoint1 = point1 + Vector3.up * MaxJumpableHeight;
                Vector3 jumpPoint2 = point2 + Vector3.up * MaxJumpableHeight;
                
                if (!Physics.CapsuleCast(jumpPoint1, jumpPoint2, radius, checkDirection, ObstacleCheckDistance, 473546752))
                {
                    // Path is clear at jump height, but blocked at current height -> jump!
                    return true;
                }
            }

            return false;
        }
    }
}
