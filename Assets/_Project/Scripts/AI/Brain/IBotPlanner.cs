public interface IBotPlanner
{
    BotDecision Plan(BotPerception p, MovementSettings settings, float gravity);
}
