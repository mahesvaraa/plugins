using Microsoft.Extensions.Logging;
using UnityEngine;
using SDG.Unturned;

namespace AdvancedAIBots.Components.States
{
    public class CombatState : IAIBotState
    {
        public void Enter(AIBotComponent bot)
        {
            if (bot.Config.DebugLogging)
                bot.Logger.LogInformation($"[Bot {bot.Profile.Id}] Entering CombatState");
        }

        public void Update(AIBotComponent bot)
        {
            if (bot.Target == null && bot.TargetZombie == null)
            {
                bot.ChangeState(new PatrolState());
                bot.MoveDirection = Vector3.zero;
                return;
            }

            // Cover system check
            if (bot.Profile.UseCoverSystem && bot.IsHealingRequired())
            {
                bot.ChangeState(new CoverState());
                return;
            }
            else if (bot.IsHealingRequired() && bot.CanHeal())
            {
                bot.ChangeState(new HealState());
                return;
            }

            Vector3 combatTargetPos;
            Vector3 combatAimPos;
            float combatDistance;
            bool isTargetVisible;

            float attackRange = bot.Profile.AttackRange;
            bool isMelee = false;
            ItemMeleeAsset meleeAsset = bot.Player.equipment.asset as ItemMeleeAsset;
            
            if (meleeAsset != null)
            {
                isMelee = true;
                attackRange = (meleeAsset.range > 0.5f) ? meleeAsset.range : 2.5f;
            }
            else if (bot.IsUsingMeleeFallback)
            {
                isMelee = true;
                attackRange = 2.5f;
            }

            if (bot.IsTargetingZombie && bot.TargetZombie != null)
            {
                combatTargetPos = bot.TargetZombie.transform.position;
                combatAimPos = combatTargetPos + Vector3.up * 1.5f;
                combatDistance = Vector3.Distance(bot.transform.position, combatTargetPos);
                isTargetVisible = true; 

                if (combatDistance < bot.Profile.ZombieThreatRadius)
                {
                    if (isMelee && meleeAsset != null) attackRange = (meleeAsset.range > 0.5f) ? meleeAsset.range : 2.5f;
                    else attackRange = bot.Profile.ZombieThreatRadius;
                }
            }
            else if (bot.Target != null)
            {
                combatTargetPos = bot.Target.transform.position;
                combatAimPos = bot.Target.look != null ? bot.Target.look.aim.position - Vector3.up * 0.45f : combatTargetPos + Vector3.up * 1.1f;
                combatDistance = Vector3.Distance(bot.transform.position, combatTargetPos);
                isTargetVisible = bot.HasTargetInSight;
            }
            else 
            {
                bot.ChangeState(new PatrolState());
                bot.MoveDirection = Vector3.zero;
                return;
            }

            Vector3 dirToCombat = combatTargetPos - bot.transform.position;
            if (dirToCombat.sqrMagnitude > 0.01f)
            {
                bot.TargetYaw = (Mathf.Atan2(dirToCombat.x, dirToCombat.z) * Mathf.Rad2Deg);
            }

            Vector3 eyePos = bot.Player.look != null ? bot.Player.look.aim.position : bot.transform.position + Vector3.up * 1.5f;
            Vector3 direction = combatAimPos - eyePos;
            float aimDistance = direction.magnitude;

            if (aimDistance > 0.1f)
            {
                bot.TargetPitch = (Mathf.Asin(Mathf.Clamp(direction.y / aimDistance, -1f, 1f)) * -Mathf.Rad2Deg) + 90f;
            }

            bot.IsSprinting = combatDistance > bot.Profile.ChaseParams.StopDistance && !bot.IsTargetingZombie;

            // --- PERSONALITY LOGIC ---
            if (bot.Profile.Personality == Models.BotPersonality.Coward)
            {
                // Coward flees if HP < 50
                if (bot.Player.life.health < 50)
                {
                    Vector3 fleeDir = -dirToCombat.normalized;
                    fleeDir.y = 0;
                    bot.MoveDirection = fleeDir * 1.5f; // run faster away
                    bot.IsSprinting = true;
                    return; 
                }
            }

            if (combatDistance <= attackRange && isTargetVisible)
            {
                if (bot.IsTargetingZombie && combatDistance < bot.Profile.ChaseParams.RetreatDistance && !isMelee)
                {
                    Vector3 backDir = -dirToCombat.normalized;
                    backDir.y = 0;
                    bot.MoveDirection = backDir * bot.Profile.ZombieRetreatSpeedMultiplier;
                }
                else if (combatDistance < bot.Profile.ChaseParams.MeleeRetreatDistance && isMelee)
                {
                    Vector3 backDir = -dirToCombat.normalized;
                    backDir.y = 0;
                    bot.MoveDirection = backDir * bot.Profile.ChaseParams.MeleeRetreatSpeedMultiplier;
                }
                else if (combatDistance < bot.Profile.ChaseParams.MeleeStopDistance && isMelee)
                {
                    bot.MoveDirection = Vector3.zero;
                    bot.StopMovement();
                }
                else if (combatDistance < bot.Profile.ChaseParams.StopDistance && !isMelee)
                {
                    if (bot.Profile.Personality == Models.BotPersonality.Aggressor)
                    {
                        // Aggressor keeps moving forward even inside stop distance!
                        bot.MoveDirection = dirToCombat.normalized * 0.5f; 
                    }
                    else if (bot.Profile.Personality == Models.BotPersonality.Sniper)
                    {
                        // Sniper tries to maintain huge distance and retreats actively
                        Vector3 backDir = -dirToCombat.normalized;
                        backDir.y = 0;
                        bot.MoveDirection = backDir;
                    }
                    else
                    {
                        if (bot.IsReloading || bot.IsHealing || bot.IsOutOfAmmoWrapper())
                        {
                            bot.ApplyEvasiveMovementWrapper();
                        }
                        else
                        {
                            bot.MoveDirection = Vector3.zero;
                            bot.StopMovement();
                        }
                    }
                }
                else if (isMelee)
                {
                    bot.MoveDirection = dirToCombat.normalized;
                }

                bot.IsSprinting = isMelee && combatDistance > bot.Profile.ChaseParams.MeleeSprintDistance;

                // For wrapper call, I'll assume bot.HandleCombatWrapper() doesn't currently take parameter
                // We'll update the AIBotComponent if needed, but for now we'll just call the default parameterless one.
                bot.HandleCombatWrapper();
                
                if (bot.IsTargetingZombie) return;
            }

            if (isTargetVisible)
            {
                Vector3 movePos = (bot.IsTargetingZombie && bot.TargetZombie != null) ? combatTargetPos : (bot.Target != null ? bot.Target.transform.position : bot.transform.position);
                Vector3 moveDir = (movePos - bot.transform.position);
                moveDir.y = 0;

                if (combatDistance <= attackRange)
                {
                    // Keep existing MoveDirection set by logic above
                }
                else if (!bot.IsTargetingZombie && bot.Target != null)
                {
                    float playerDist = Vector3.Distance(bot.transform.position, bot.Target.transform.position);
                    float distFactor = isMelee ? 1.0f : Mathf.Clamp01(playerDist / (bot.Profile.AttackRange * 1.5f));
                    bot.MoveDirection = moveDir.normalized * distFactor;
                }
                else
                {
                    float minMoveDist = isMelee ? bot.Profile.ChaseParams.MeleeStopDistance : bot.Profile.ChaseParams.StopDistance;
                    if (combatDistance > minMoveDist)
                    {
                        bot.MoveDirection = moveDir.normalized;
                    }
                }
                bot.ClearPath();
            }
            else if (!bot.IsTargetingZombie && bot.Target != null)
            {
                bot.NavigateToPath(bot.Target.transform.position);
            }
            else
            {
                bot.MoveDirection = Vector3.zero;
            }
        }

        public void Exit(AIBotComponent bot)
        {
        }
    }
}