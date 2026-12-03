using UnityEngine;

namespace AdvancedAIBots.Components
{
    public class ChaseState : IAIBotState
    {
        public void Enter(AIBotComponent bot)
        {
        }

        public void Update(AIBotComponent bot)
        {
            // Возвращаемся в патруль если все цели утеряны
            if (bot.Target == null && bot.TargetZombie == null)
            {
                bot.ChangeState(new PatrolState());
                return;
            }

            // Оставляем bot.MoveDirection нетронутым!
            // UpdateAI() уже произвел точнейшие вычисления идеального направления 
            // (укрытия, отступление, сближение или Pathfinding) прямо перед вызовом этого Update.
            // Перезапись m_MoveDirection здесь всё сломает, так что мы просто позволяем UpdateAI управлять боем.
        }

        public void Exit(AIBotComponent bot)
        {
        }
    }
}
