using System.Collections.Generic;
using UnityEngine;

namespace Deathrun
{
    [System.Serializable]
    public class SuspiciousSpotSensor : ISensor
    {
        // a hatótáv a legnagyobb ugrástáv ennyiszerese
        [SerializeField] private float rangeMultiplier = 1.2f;
        // az egymáshoz ennyire közeli halálok egy helynek számítanak
        [SerializeField] private float deathClusterRadius = 1.5f;

        public void Sense(BotSenseContext ctx, BotPerception p)
        {
            float range = p.Self.MaxJumpDistance * rangeMultiplier * ctx.SightMultiplier;
            SuspiciousInfo info = default;

            float nearestTrap = range;
            for (int i = 0; i < ctx.Traps.Length; i++)
            {
                Trap trap = ctx.Traps[i];
                if (!trap.CanActivate || !ctx.KnowsTrap(i)) continue;

                // a veszélyzóna közeli széle: ott kell megállni, nem a pivotnál
                float edge = p.Self.Facing > 0 ? trap.StrikeXMin : trap.StrikeXMax;
                Vector2 position = new Vector2(edge, trap.transform.position.y);
                float distance = DistanceAhead(p, position);
                if (distance < 0f || distance > nearestTrap) continue;

                nearestTrap = distance;
                info.HasTrap = true;
                info.TrapPosition = position;
            }

            IReadOnlyList<Vector2> deaths = ctx.Deaths.Positions;
            float nearestDeath = range;
            for (int i = 0; i < deaths.Count; i++)
            {
                float distance = DistanceAhead(p, deaths[i]);
                if (distance < 0f || distance > nearestDeath) continue;

                nearestDeath = distance;
                info.HasDeathSpot = true;
                info.DeathSpot = deaths[i];
            }

            if (info.HasDeathSpot)
                info.DeathCount = CountNear(deaths, info.DeathSpot);

            p.Suspicious = info;
        }

        // negatív, ha a pont a bot mögött van
        private static float DistanceAhead(BotPerception p, Vector2 point)
        {
            return (point.x - p.Self.Position.x) * p.Self.Facing;
        }

        private int CountNear(IReadOnlyList<Vector2> deaths, Vector2 spot)
        {
            int count = 0;
            for (int i = 0; i < deaths.Count; i++)
            {
                if (Vector2.Distance(deaths[i], spot) <= deathClusterRadius)
                    count++;
            }

            return count;
        }

        public void DrawGizmos(BotSenseContext ctx, BotPerception p)
        {
            Gizmos.color = SensorCast.ArmedColor;

            if (p.Suspicious.HasTrap)
            {
                Gizmos.DrawLine(p.Self.Position, p.Suspicious.TrapPosition);
                Gizmos.DrawWireSphere(p.Suspicious.TrapPosition, 0.4f);
            }

            if (p.Suspicious.HasDeathSpot)
                Gizmos.DrawWireSphere(p.Suspicious.DeathSpot, deathClusterRadius);
        }
    }
}
