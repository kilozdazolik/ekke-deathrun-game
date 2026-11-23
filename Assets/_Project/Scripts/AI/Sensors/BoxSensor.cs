using UnityEngine;

namespace Deathrun
{
    // "Dobozszenzor": kijelöli, mekkora részt lát a bot a pályából (a rácsot az OccupancyMap adja),
    // és összegyűjti a látótérben lévő csapdák collidereit.
    [System.Serializable]
    public class BoxSensor : ISensor
    {
        // előre a legnagyobb ugrástáv ennyiszereséig lát
        [SerializeField] private float rangeMultiplier = 1.2f;
        [SerializeField] private float behind = 3f;
        [SerializeField] private float below = 6f;
        // a falugrás csúcsán a fej fölött ennyit még lát
        [SerializeField] private float aboveMargin = 1f;

        public void Sense(BotSenseContext ctx, BotPerception p)
        {
            p.Map = OccupancyMap.GetShared(ctx.GroundLayer, ctx.HazardLayer);
            p.View = ViewRect(ctx, p);
            CollectBoxes(ctx, p);
        }

        private Rect ViewRect(BotSenseContext ctx, BotPerception p)
        {
            float range = p.Self.MaxJumpDistance * rangeMultiplier * ctx.SightMultiplier;
            float gravity = Mathf.Max(Mathf.Abs(Physics2D.gravity.y) * ctx.Body.gravityScale, 0.0001f);
            float wallJumpHeight = ctx.Settings.WallJumpForce.y * ctx.Settings.WallJumpForce.y / (2f * gravity);
            float above = wallJumpHeight + ctx.Settings.StandHeight + aboveMargin;

            Vector2 feet = p.Self.Feet;
            float left = p.Self.Facing > 0 ? feet.x - behind : feet.x - range;

            return new Rect(left, feet.y - below, range + behind, below + above);
        }

        private static void CollectBoxes(BotSenseContext ctx, BotPerception p)
        {
            int count = 0;
            Trap lastSwept = null;

            for (int i = 0; i < ctx.TrapColliders.Length && count < BotPerception.MaxDynamicBoxes; i++)
            {
                Collider2D c = ctx.TrapColliders[i];
                // a csapóajtó elsütéskor kikapcsolja a padló colliderét: onnantól nincs ott semmi
                if (c == null || !c.enabled || !c.gameObject.activeInHierarchy) continue;

                Trap owner = ctx.TrapColliderOwners[i];
                bool deadly = ctx.IsHazard(c);
                // élesben a söprő csapda teljes útja veszélyes, nem csak ahol most jár; csapdánként egyszer
                bool swept = deadly && owner.Sweeps && owner.IsDangerous;
                if (swept && owner == lastSwept) continue;

                Bounds b = swept ? owner.DangerBounds : c.bounds;
                Rect rect = new Rect(b.min, b.size);
                if (!rect.Overlaps(p.View)) continue;
                if (!deadly && c.isTrigger) continue;
                if (swept) lastSwept = owner;

                p.Boxes[count++] = new DynamicBox
                {
                    Rect = rect,
                    Kind = deadly ? BoxKind.Deadly : BoxKind.Solid,
                    IsActive = deadly && owner.IsDangerous
                };
            }

            p.BoxCount = count;
        }

        // zöld = szilárd cella, lila = halálos cella, narancs = csapda-doboz (lila, ha éppen élesben jár)
        public void DrawGizmos(BotSenseContext ctx, BotPerception p)
        {
            if (p.Map == null) return;

            Gizmos.color = Color.white;
            Gizmos.DrawWireCube(p.View.center, p.View.size);

            OccupancyMap map = p.Map;
            Vector3 cellSize = Vector3.one * (OccupancyMap.CellSize * 0.9f);

            for (int y = map.RowOf(p.View.yMin); y <= map.RowOf(p.View.yMax); y++)
            {
                for (int x = map.ColumnOf(p.View.xMin); x <= map.ColumnOf(p.View.xMax); x++)
                {
                    Cell cell = map.Get(x, y);
                    if (cell == Cell.Empty) continue;

                    Gizmos.color = cell == Cell.Solid ? SensorCast.HitColor : SensorCast.DeadlyColor;
                    Vector3 center = new Vector3(map.LeftOf(x), map.BottomOf(y)) + Vector3.one * (OccupancyMap.CellSize * 0.5f);
                    Gizmos.DrawWireCube(center, cellSize);
                }
            }

            for (int i = 0; i < p.BoxCount; i++)
            {
                DynamicBox box = p.Boxes[i];
                Gizmos.color = box.IsActive ? SensorCast.DeadlyColor : SensorCast.ArmedColor;
                Gizmos.DrawWireCube(box.Rect.center, box.Rect.size);
            }
        }
    }
}
