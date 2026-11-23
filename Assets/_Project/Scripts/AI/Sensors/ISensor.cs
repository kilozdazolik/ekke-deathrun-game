namespace Deathrun
{
    public interface ISensor
    {
        void Sense(BotSenseContext ctx, BotPerception p);
        void DrawGizmos(BotSenseContext ctx, BotPerception p);
    }
}
