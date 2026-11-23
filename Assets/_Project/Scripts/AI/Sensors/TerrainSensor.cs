using UnityEngine;

namespace Deathrun
{
    [System.Serializable]
    public class TerrainSensor : ISensor
    {
        [SerializeField] private float spacing = 0.5f;
        // a hatótáv a legnagyobb ugrástáv ennyiszerese
        [SerializeField] private float rangeMultiplier = 1.2f;
        // ennél mélyebben már nem keres talajt, az szakadék
        [SerializeField] private float maxDrop = 6f;

        public void Sense(BotSenseContext ctx, BotPerception p)
        {
            float step = Mathf.Max(spacing, 0.1f);
            float range = p.Self.MaxJumpDistance * rangeMultiplier * ctx.SightMultiplier;
            int count = Mathf.Min(Mathf.CeilToInt(range / step), p.Terrain.Length);

            Vector2 feet = p.Self.Feet;
            float probeTop = ctx.Settings.StandHeight;

            for (int i = 0; i < count; i++)
            {
                float x = feet.x + p.Self.Facing * (i + 1) * step;
                // Fejmagasságból indul: ha ott már fal van, a sugár a fal belsejéből indul,
                // és a találat a kezdőpont lesz, vagyis "legalább fejmagas akadály".
                Vector2 origin = new Vector2(x, feet.y + probeTop);

                bool hit = SensorCast.Nearest(origin, Vector2.down, probeTop + maxDrop,
                    ctx.GroundAndHazardFilter, out RaycastHit2D nearest);

                p.Terrain[i] = new TerrainSample
                {
                    HasGround = hit,
                    Point = hit ? nearest.point : new Vector2(x, feet.y - maxDrop),
                    Deadly = hit && ctx.IsHazard(nearest.collider)
                };
            }

            p.TerrainCount = count;
        }

        public void DrawGizmos(BotSenseContext ctx, BotPerception p)
        {
            float top = p.Self.Feet.y + ctx.Settings.StandHeight;

            for (int i = 0; i < p.TerrainCount; i++)
            {
                TerrainSample sample = p.Terrain[i];

                Gizmos.color = SensorCast.ColorFor(sample.HasGround, sample.Deadly);
                Gizmos.DrawLine(new Vector3(sample.Point.x, top), sample.Point);
                Gizmos.DrawSphere(sample.Point, 0.05f);
            }
        }
    }
}
