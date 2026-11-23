using UnityEngine;

namespace Deathrun
{
    // A következő célpont. Most mindig a FinishLine; később itt lesznek az útvonalpontok.
    public class GoalSensor : ISensor
    {
        public void Sense(BotSenseContext ctx, BotPerception p)
        {
            if (ctx.Finish == null)
            {
                p.Target = default;
                return;
            }

            Vector2 position = ctx.Transform.position;
            Vector2 target = ctx.Finish.transform.position;
            float dx = target.x - position.x;

            p.Target = new TargetInfo
            {
                HasTarget = true,
                Position = target,
                HorizontalDistance = Mathf.Abs(dx),
                Direction = dx >= 0f ? 1 : -1,
                IsFinish = true,
                Area = ctx.FinishArea
            };
        }

        public void DrawGizmos(BotSenseContext ctx, BotPerception p)
        {
            if (!p.Target.HasTarget) return;

            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(p.Self.Position, p.Target.Position);
        }
    }
}
