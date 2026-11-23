namespace Deathrun
{
    public readonly struct BotDecision
    {
        public static readonly BotDecision None = default;

        public readonly bool HasAction;
        public readonly BotAction Action;
        public readonly float Duration;
        public readonly Maneuver Maneuver;

        public BotDecision(BotAction action, float duration = 0f)
        {
            HasAction = true;
            Action = action;
            Duration = duration;
            Maneuver = null;
        }

        public BotDecision(Maneuver maneuver)
        {
            HasAction = true;
            Action = BotAction.Maneuver;
            Duration = 0f;
            Maneuver = maneuver;
        }
    }
}
