using UnityEngine;
using Microsoft.Extensions.Logging;

namespace AdvancedAIBots.Components.States
{
    public class CoverState : IAIBotState
    {
        private Vector3 m_CoverPosition;
        private bool m_HasCover = false;
        private float m_SearchTime = 0f;

        public void Enter(AIBotComponent bot)
        {
            if (bot.Config.DebugLogging)
                bot.Logger.LogInformation($"[Bot {bot.Profile.Id}] Entering CoverState");

            FindCover(bot);
        }

        public void Update(AIBotComponent bot)
        {
            if (!m_HasCover)
            {
                if (Time.realtimeSinceStartup - m_SearchTime > 2f)
                {
                    FindCover(bot);
                }
                
                if (!m_HasCover)
                {
                    // Can't find cover, fallback to Combat or Patrol
                    if (bot.Target != null || bot.TargetZombie != null)
                        bot.ChangeState(new CombatState());
                    else
                        bot.ChangeState(new PatrolState());
                    return;
                }
            }

            float dist = Vector3.Distance(bot.transform.position, m_CoverPosition);
            if (dist > 1.5f)
            {
                // Navigate to cover
                bot.NavigateTo(m_CoverPosition);
                bot.IsSprinting = true; // Run to cover!
            }
            else
            {
                // In cover. Stop moving.
                bot.StopMovement();
                bot.IsCrouching = true;

                // Heal if needed while in cover
                if (bot.IsHealingRequired() && bot.CanHeal() && !bot.IsHealing)
                {
                    bot.TryHealWrapper();
                }

                // If fully healed or can't heal anymore, leave cover
                if (!bot.IsHealingRequired() || !bot.CanHeal())
                {
                    if (bot.Target != null || bot.TargetZombie != null)
                        bot.ChangeState(new CombatState());
                    else
                        bot.ChangeState(new PatrolState());
                }
            }
        }

        public void Exit(AIBotComponent bot)
        {
            bot.IsCrouching = false;
        }

        private void FindCover(AIBotComponent bot)
        {
            m_SearchTime = Time.realtimeSinceStartup;
            m_HasCover = false;

            Vector3 threatPos;
            if (bot.Target != null) threatPos = bot.Target.transform.position;
            else if (bot.TargetZombie != null) threatPos = bot.TargetZombie.transform.position;
            else return;

            // Search for NavMesh nodes around the bot
            if (global::AstarPath.active != null)
            {
                var nnConstraint = Pathfinding.NNConstraint.Walkable;
                
                // Sample points around the bot in a radius 
                for (int i = 0; i < 8; i++)
                {
                    Vector2 randomCircle = UnityEngine.Random.insideUnitCircle.normalized * UnityEngine.Random.Range(5f, 15f);
                    Vector3 samplePoint = bot.transform.position + new Vector3(randomCircle.x, 0, randomCircle.y);
                    
                    var info = global::AstarPath.active.GetNearest(samplePoint, nnConstraint);
                    if (info.node != null)
                    {
                        Vector3 nodePos = (Vector3)info.node.position;
                        
                        // Check line of sight from threat to this cover point
                        Vector3 dirToNode = (nodePos - threatPos).normalized;
                        float distToNode = Vector3.Distance(threatPos, nodePos);
                        
                        // Raycast from threat towards cover point. If we hit something BEFORE the node, it's cover!
                        int layerMask = SDG.Unturned.RayMasks.BLOCK_COLLISION & ~(1 << 10 /* Player layer if ignoring players */);
                        
                        if (Physics.Raycast(threatPos + Vector3.up * 1f, dirToNode, out RaycastHit hit, distToNode, layerMask))
                        {
                            // we hit something. is it close to the node?
                            if (Vector3.Distance(hit.point, nodePos) < 2f)
                            {
                                m_CoverPosition = nodePos;
                                m_HasCover = true;
                                return;
                            }
                        }
                    }
                }
            }
        }
    }
}
