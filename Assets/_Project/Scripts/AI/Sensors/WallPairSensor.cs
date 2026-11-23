using UnityEngine;

namespace Deathrun
{
    [System.Serializable]
    public class WallPairSensor : ISensor
    {
        [SerializeField] private float range = 4f;

        public void Sense(BotSenseContext ctx, BotPerception p)
        {
            Vector2 center = ctx.BodyCollider.bounds.center;

            bool left = SensorCast.Nearest(center, Vector2.left, range, ctx.GroundFilter, out RaycastHit2D leftHit);
            bool right = SensorCast.Nearest(center, Vector2.right, range, ctx.GroundFilter, out RaycastHit2D rightHit);

            p.Walls = new WallInfo
            {
                HasLeft = left,
                HasRight = right,
                LeftPoint = left ? leftHit.point : center + Vector2.left * range,
                RightPoint = right ? rightHit.point : center + Vector2.right * range
            };
        }

        public void DrawGizmos(BotSenseContext ctx, BotPerception p)
        {
            Draw(p, p.Walls.HasLeft, p.Walls.LeftPoint);
            Draw(p, p.Walls.HasRight, p.Walls.RightPoint);
        }

        private static void Draw(BotPerception p, bool hasWall, Vector2 point)
        {
            Gizmos.color = SensorCast.ColorFor(hasWall, false);
            Gizmos.DrawLine(new Vector3(p.Self.Position.x, point.y), point);
        }
    }
}
