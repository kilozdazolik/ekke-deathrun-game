namespace Deathrun
{
    public interface IBotPlanner
    {
        // minden élet elején: innen tudja a tervező a bot profilját és véletlenforrását
        void Begin(BotProfile profile, BotRandom random);

        BotDecision Plan(BotPerception p, MovementSettings settings, float gravity);
    }
}
