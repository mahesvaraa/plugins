using UnityEngine;
using Microsoft.Extensions.Logging;

namespace AdvancedAIBots.Components.States
{
    public class HealState : IAIBotState
    {
        public void Enter(AIBotComponent bot)
        {
            if (bot.Config.DebugLogging)
                bot.Logger.LogInformation($"[Bot {bot.Profile.Id}] Entering HealState");
                
            bot.IsSprinting = false;
            bot.TryHealWrapper();
        }

        public void Update(AIBotComponent bot)
        {
            bot.ApplyEvasiveMovementWrapper();

            if (!bot.IsHealing)
            {
                if (bot.Target != null || bot.TargetZombie != null)
                {
                    bot.ChangeState(new CombatState());
                }
                else
                {
                    bot.ChangeState(new PatrolState());
                }
            }
        }

        public void Exit(AIBotComponent bot)
        {
        }
    }
}
