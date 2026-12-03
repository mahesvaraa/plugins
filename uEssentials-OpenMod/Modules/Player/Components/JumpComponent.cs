using System;
using SDG.Unturned;
using UnityEngine;

namespace UEssentialsOpenMod.Modules.Player.Components
{
    public class JumpComponent : MonoBehaviour
    {
        public int MaxJumps { get; set; } = 1;
        public int JumpsRemaining { get; set; } = 0;
        public bool WasGrounded { get; private set; } = true;
        public bool JumpInputWasHeld { get; set; } = false;

        private PlayerMovement? m_Movement;

        public void Awake()
        {
            m_Movement = GetComponent<PlayerMovement>();
        }

        public void Update()
        {
            if (m_Movement == null) return;

            bool isGrounded = m_Movement.isGrounded;

            if (isGrounded)
            {
                if (!WasGrounded || JumpsRemaining < MaxJumps - 1)
                {
                    ResetJumps();
                }
            }

            WasGrounded = isGrounded;
        }

        public void ResetJumps()
        {
            // First jump is from the ground, so if MaxJumps is 2 (double jump), 
            // we have 1 extra jump in the air.
            JumpsRemaining = MaxJumps - 1;
        }

        public bool ConsumeJump()
        {
            if (JumpsRemaining > 0)
            {
                JumpsRemaining--;
                return true;
            }
            return false;
        }
    }
}
