using UnityEngine;

namespace Deathrun
{
    [System.Serializable]
    public class HazardSensor : ISensor
    {
        // a hatótáv a legnagyobb ugrástáv ennyiszerese
        [SerializeField] private float rangeMultiplier = 1.2f;
        // a talp alatt is figyel ennyivel, hogy a padlóba rejtett csapdát is lássa
        [SerializeField] private float depthBelowFeet = 1f;

        private readonly Collider2D[] _results = new Collider2D[8];

        public void Sense(BotSenseContext ctx, BotPerception p)
        {
            Vector2 feet = p.Self.Feet;
            int facing = p.Self.Facing;

            // a figyelt terület a bot előtt: felfelé addig ér, ameddig a futó feje a legnagyobb ugrásnál feljut
            float range = p.Self.MaxJumpDistance * rangeMultiplier * ctx.SightMultiplier;
            float top = p.Self.DoubleJumpHeight + ctx.Settings.StandHeight;
            Vector2 size = new Vector2(range, top + depthBelowFeet);
            Vector2 center = feet + new Vector2(facing * range * 0.5f, (top - depthBelowFeet) * 0.5f);

            int count = Physics2D.OverlapBox(center, size, 0f, ctx.HazardFilter, _results);

            p.Hazard = default;
            float nearest = float.MaxValue;

            for (int i = 0; i < count; i++)
            {
                Trap trap = _results[i].GetComponentInParent<Trap>();
                Consider(IsSweeping(trap) ? trap.DangerBounds : _results[i].bounds, trap, feet, facing, p, ref nearest);
            }

            // az élesben söprő csapda útja akkor is veszély, ha maga a penge vagy fűrész épp nincs a bot előtt
            Rect window = new Rect(center - size * 0.5f, size);
            foreach (Trap trap in ctx.Traps)
            {
                if (!IsSweeping(trap)) continue;

                Bounds danger = trap.DangerBounds;
                if (window.Overlaps(new Rect(danger.min, danger.size)))
                    Consider(danger, trap, feet, facing, p, ref nearest);
            }
        }

        private static bool IsSweeping(Trap trap) => trap != null && trap.Sweeps && trap.IsDangerous;

        private static void Consider(Bounds bounds, Trap trap, Vector2 feet, int facing, BotPerception p, ref float nearest)
        {
            float distance = facing > 0 ? bounds.min.x - feet.x : feet.x - bounds.max.x;
            if (distance >= nearest) return;

            HazardInfo info = Describe(bounds, trap);
            if (IsHarmlessForever(info)) return;

            nearest = distance;
            p.Hazard = info;
        }

        // csapdához nem tartozó veszély (láva, FallZone) mindig aktív
        private static HazardInfo Describe(Bounds bounds, Trap trap)
        {
            return new HazardInfo
            {
                HasHazard = true,
                Min = bounds.min,
                Max = bounds.max,
                IsActive = trap == null || trap.IsDangerous,
                TimeUntilSafe = trap == null ? float.PositiveInfinity : trap.TimeUntilSafe,
                EarliestActivation = trap == null ? 0f : trap.TimeUntilReady
            };
        }

        private static bool IsHarmlessForever(HazardInfo info)
        {
            return !info.IsActive && float.IsPositiveInfinity(info.EarliestActivation);
        }

        // lila = most veszélyes, narancs = most nem, de még elsülhet
        public void DrawGizmos(BotSenseContext ctx, BotPerception p)
        {
            if (!p.Hazard.HasHazard) return;

            Gizmos.color = p.Hazard.IsActive ? SensorCast.DeadlyColor : SensorCast.ArmedColor;
            Gizmos.DrawWireCube((p.Hazard.Min + p.Hazard.Max) * 0.5f, p.Hazard.Max - p.Hazard.Min);
        }
    }
}
