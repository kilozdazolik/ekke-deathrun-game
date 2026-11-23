using UnityEngine;

namespace Deathrun
{
    [System.Serializable]
    public class ObstacleSensor : ISensor
    {
        // a hatótáv a legnagyobb ugrástáv ennyiszerese
        [SerializeField] private float rangeMultiplier = 1.2f;

        // ha az alsó sugarak legfeljebb ennyivel a felsők mögött találnak, az még ugyanaz az akadály
        private const float SameObstacleDepth = 0.5f;
        private const float TopProbeInset = 0.1f;
        private const float TopProbeMargin = 0.25f;

        public void Sense(BotSenseContext ctx, BotPerception p)
        {
            MovementSettings s = ctx.Settings;
            float range = Range(ctx, p);

            // két sugár a guggolómagasság alatt, kettő a guggoló- és az állómagasság között
            float low = NearestOfTwo(ctx, p, range,
                s.CrouchHeight * 0.25f, s.CrouchHeight * 0.75f, out Vector2 lowPoint);
            float high = NearestOfTwo(ctx, p, range,
                Mathf.Lerp(s.CrouchHeight, s.StandHeight, 0.25f),
                Mathf.Lerp(s.CrouchHeight, s.StandHeight, 0.75f), out Vector2 highPoint);

            if (float.IsPositiveInfinity(low) && float.IsPositiveInfinity(high))
            {
                p.Obstacle = default;
                return;
            }

            bool blocked = low <= high + SameObstacleDepth;

            p.Obstacle = new ObstacleInfo
            {
                HasObstacle = true,
                Point = low < high ? lowPoint : highPoint,
                Clearance = blocked ? Clearance.Blocked : Clearance.Crouching,
                TopY = blocked ? MeasureTop(ctx, p, lowPoint.x) : 0f
            };
        }

        private float Range(BotSenseContext ctx, BotPerception p)
        {
            return p.Self.MaxJumpDistance * rangeMultiplier * ctx.SightMultiplier;
        }

        private static float NearestOfTwo(BotSenseContext ctx, BotPerception p, float range,
            float heightA, float heightB, out Vector2 point)
        {
            float a = Cast(ctx, p, range, heightA, out Vector2 pointA);
            float b = Cast(ctx, p, range, heightB, out Vector2 pointB);

            point = a <= b ? pointA : pointB;
            return Mathf.Min(a, b);
        }

        private static float Cast(BotSenseContext ctx, BotPerception p, float range,
            float height, out Vector2 point)
        {
            Vector2 origin = p.Self.Feet + Vector2.up * height;
            Vector2 direction = Vector2.right * p.Self.Facing;

            bool hit = SensorCast.Nearest(origin, direction, range, ctx.GroundFilter, out RaycastHit2D nearest);

            point = nearest.point;
            return hit ? nearest.distance : float.PositiveInfinity;
        }

        private static float MeasureTop(BotSenseContext ctx, BotPerception p, float faceX)
        {
            float probeHeight = p.Self.DoubleJumpHeight + TopProbeMargin;
            Vector2 origin = new Vector2(faceX + p.Self.Facing * TopProbeInset, p.Self.Feet.y + probeHeight);

            // Ha az akadály magasabb a legnagyobb ugrásnál, a sugár a belsejéből indul,
            // és a találat a kezdőpont lesz.
            bool hit = SensorCast.Nearest(origin, Vector2.down, probeHeight, ctx.GroundFilter, out RaycastHit2D top);

            return hit ? top.point.y : p.Self.Feet.y;
        }

        // zöld = szabad az út, sárga = át lehet csúszni alatta, piros = elzárja (a függőleges vonal a tetejéig ér)
        public void DrawGizmos(BotSenseContext ctx, BotPerception p)
        {
            Vector3 from = p.Self.Feet + Vector2.up * (ctx.Settings.CrouchHeight * 0.5f);

            if (!p.Obstacle.HasObstacle)
            {
                Gizmos.color = Color.green;
                Gizmos.DrawLine(from, from + Vector3.right * p.Self.Facing * Range(ctx, p));
                return;
            }

            Vector3 face = new Vector3(p.Obstacle.Point.x, from.y);
            bool blocked = p.Obstacle.Clearance == Clearance.Blocked;

            Gizmos.color = blocked ? Color.red : Color.yellow;
            Gizmos.DrawLine(from, face);

            if (blocked)
                Gizmos.DrawLine(new Vector3(face.x, p.Self.Feet.y), new Vector3(face.x, p.Obstacle.TopY));
        }
    }
}
