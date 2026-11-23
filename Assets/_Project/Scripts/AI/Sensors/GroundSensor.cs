using UnityEngine;

namespace Deathrun
{
    [System.Serializable]
    public class GroundSensor : ISensor
    {
        [SerializeField] private float maxDistance = 20f;
        // a sugár ennyivel a talp fölül indul, hogy ne a talaj belsejéből induljon
        [SerializeField] private float startOffset = 0.1f;

        public void Sense(BotSenseContext ctx, BotPerception p)
        {
            Vector2 origin = p.Self.Feet + Vector2.up * startOffset;

            bool hit = SensorCast.Nearest(origin, Vector2.down, maxDistance + startOffset,
                ctx.GroundAndHazardFilter, out RaycastHit2D nearest);

            p.GroundBelow = new GroundInfo
            {
                HasGround = hit,
                Distance = hit ? Mathf.Max(0f, nearest.distance - startOffset) : maxDistance,
                Deadly = hit && ctx.IsHazard(nearest.collider)
            };
        }

        public void DrawGizmos(BotSenseContext ctx, BotPerception p)
        {
            Gizmos.color = SensorCast.ColorFor(p.GroundBelow.HasGround, p.GroundBelow.Deadly);
            Vector3 feet = p.Self.Feet;
            Gizmos.DrawLine(feet, feet + Vector3.down * p.GroundBelow.Distance);
        }
    }
}
