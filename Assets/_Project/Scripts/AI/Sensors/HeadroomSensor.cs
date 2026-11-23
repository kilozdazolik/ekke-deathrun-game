using UnityEngine;

namespace Deathrun
{
    // A TerrainSensor mintáit egészíti ki, ezért utána kell futnia.
    public class HeadroomSensor : ISensor
    {
        // a sugár ennyivel a talaj fölül indul, hogy ne magát a talajt találja el
        private const float StartOffset = 0.05f;

        public void Sense(BotSenseContext ctx, BotPerception p)
        {
            float standHeight = ctx.Settings.StandHeight;
            float crouchHeight = ctx.Settings.CrouchHeight;

            for (int i = 0; i < p.TerrainCount; i++)
            {
                if (!p.Terrain[i].HasGround) continue;

                Vector2 origin = p.Terrain[i].Point + Vector2.up * StartOffset;

                bool hit = SensorCast.Nearest(origin, Vector2.up, standHeight - StartOffset,
                    ctx.GroundAndHazardFilter, out RaycastHit2D nearest);

                float freeHeight = hit ? nearest.distance + StartOffset : standHeight;

                p.Terrain[i].Headroom = ToClearance(freeHeight, standHeight, crouchHeight);
            }
        }

        private static Clearance ToClearance(float freeHeight, float standHeight, float crouchHeight)
        {
            if (freeHeight >= standHeight) return Clearance.Standing;
            if (freeHeight >= crouchHeight) return Clearance.Crouching;
            return Clearance.Blocked;
        }

        // csak ott rajzol, ahol a futó állva nem fér át: sárga = guggolva átfér, piros = sehogy
        public void DrawGizmos(BotSenseContext ctx, BotPerception p)
        {
            for (int i = 0; i < p.TerrainCount; i++)
            {
                TerrainSample sample = p.Terrain[i];
                if (sample.Headroom == Clearance.Standing) continue;

                Gizmos.color = sample.Headroom == Clearance.Crouching ? Color.yellow : Color.red;
                Vector3 from = sample.Point;
                Gizmos.DrawLine(from, from + Vector3.up * ctx.Settings.StandHeight);
            }
        }
    }
}
