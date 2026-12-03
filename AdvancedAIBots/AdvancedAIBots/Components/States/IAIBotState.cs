namespace AdvancedAIBots.Components
{
    public interface IAIBotState
    {
        void Enter(AIBotComponent bot);
        void Update(AIBotComponent bot);
        void Exit(AIBotComponent bot);
    }
}
