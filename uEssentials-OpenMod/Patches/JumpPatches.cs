using HarmonyLib;
using SDG.Unturned;
using UnityEngine;
using UEssentialsOpenMod.Modules.Player.Components;

namespace UEssentialsOpenMod.Patches
{
    [HarmonyPatch(typeof(PlayerMovement))]
    internal static class JumpPatches
    {
        [HarmonyPatch(nameof(PlayerMovement.simulate), 
            typeof(uint), typeof(int), typeof(int), typeof(int), 
            typeof(float), typeof(float), typeof(bool), typeof(bool), typeof(float))]
        [HarmonyPrefix]
        private static void PrefixSimulate(
            PlayerMovement __instance, 
            bool inputJump)
        {
            if (__instance.player == null || __instance.player.life.isBroken)
                return;

            if (!__instance.TryGetComponent<JumpComponent>(out var jumpComp))
                return;

            if (!inputJump)
            {
                jumpComp.JumpInputWasHeld = false;
                return;
            }

            if (__instance.isGrounded)
            {
                jumpComp.JumpInputWasHeld = true;
                return;
            }

            // Air jump logic
            if (!jumpComp.JumpInputWasHeld)
            {
                jumpComp.JumpInputWasHeld = true;

                float mastery = __instance.player.skills.mastery(0, 6);
                byte staminaCost = (byte)(10f * (1f - mastery * 0.5f));

                if (__instance.player.life.stamina >= staminaCost && jumpComp.ConsumeJump())
                {
                    float jumpMultiplier = __instance.pluginJumpMultiplier;
                    
                    // Reduce air jump force to 6.0 (vanilla is 7.0) to make it feel less "aggressive"
                    float airJumpForce = 6.0f * (1f + mastery * 0.25f) * jumpMultiplier;
                    
                    // Instead of snapping velocity to airJumpForce, we add it to current velocity
                    // but clamp the result so it doesn't exceed a reasonable limit.
                    // This makes the transition smoother, especially when falling.
                    float newVerticalVelocity = __instance.velocity.y + airJumpForce;
                    
                    // Clamp to 1.2x airJumpForce to prevent stacking too much speed if multiple jumps are used quickly
                    __instance.velocity.y = UnityEngine.Mathf.Min(newVerticalVelocity, airJumpForce * 1.1f);
                    
                    // Consume stamina
                    __instance.player.life.askTire(staminaCost);
                }
            }
        }
    }
}
