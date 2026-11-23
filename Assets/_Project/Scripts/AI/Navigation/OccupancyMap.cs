using System.Collections.Generic;
using UnityEngine;

namespace Deathrun
{
    public enum Cell : byte { Empty, Solid, Deadly }

    // A pálya mozdulatlan része rácsként: egyszer épül fel, minden bot ezt olvassa.
    // A csapdák colliderei kimaradnak, mert változnak; azokat a BoxSensor látja dobozként.
    public class OccupancyMap
    {
        public const float CellSize = 0.25f;

        // ennyivel nagyobb a rács a talajnál, hogy a pálya alatti FallZone és a fej fölötti tér is beleférjen
        private static readonly Vector2 MarginBelow = new Vector2(2f, 4f);
        private static readonly Vector2 MarginAbove = new Vector2(2f, 8f);

        private static OccupancyMap _shared;

        private readonly Cell[] _cells;

        public Vector2 Origin { get; }
        public int Width { get; }
        public int Height { get; }

        private OccupancyMap(Vector2 origin, int width, int height)
        {
            Origin = origin;
            Width = width;
            Height = height;
            _cells = new Cell[width * height];
        }

        public static OccupancyMap GetShared(LayerMask groundLayer, LayerMask hazardLayer)
        {
            return _shared ??= Build(groundLayer, hazardLayer);
        }

        // Kikapcsolt domain reload mellett a statikus mező megmaradna két Play között.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetShared()
        {
            _shared = null;
        }

        public Cell Get(int x, int y)
        {
            if (x < 0 || y < 0 || x >= Width || y >= Height) return Cell.Empty;
            return _cells[y * Width + x];
        }

        public int ColumnOf(float worldX) => Mathf.FloorToInt((worldX - Origin.x) / CellSize);
        public int RowOf(float worldY) => Mathf.FloorToInt((worldY - Origin.y) / CellSize);
        public float LeftOf(int column) => Origin.x + column * CellSize;
        public float BottomOf(int row) => Origin.y + row * CellSize;

        private static OccupancyMap Build(LayerMask groundLayer, LayerMask hazardLayer)
        {
            ContactFilter2D groundFilter = Filter(groundLayer, false);
            ContactFilter2D hazardFilter = Filter(hazardLayer, true);

            Bounds level = StaticGroundBounds(groundFilter);
            // a cellahatárok a CellSize egész többszörösein vannak, így a tile-ok széle pontosan cellahatárra esik
            Vector2 min = Snap((Vector2)level.min - MarginBelow, Mathf.Floor);
            Vector2 max = Snap((Vector2)level.max + MarginAbove, Mathf.Ceil);

            int width = Mathf.RoundToInt((max.x - min.x) / CellSize);
            int height = Mathf.RoundToInt((max.y - min.y) / CellSize);
            OccupancyMap map = new OccupancyMap(min, width, height);

            List<Collider2D> hits = new List<Collider2D>();
            Dictionary<Collider2D, bool> trapOwned = new Dictionary<Collider2D, bool>();

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    Vector2 center = min + new Vector2(x + 0.5f, y + 0.5f) * CellSize;

                    Cell cell = Cell.Empty;
                    if (HitsStatic(center, groundFilter, hits, trapOwned)) cell = Cell.Solid;
                    else if (HitsStatic(center, hazardFilter, hits, trapOwned)) cell = Cell.Deadly;

                    map._cells[y * width + x] = cell;
                }
            }

            return map;
        }

        private static Bounds StaticGroundBounds(ContactFilter2D groundFilter)
        {
            Bounds bounds = default;
            bool any = false;

            foreach (Collider2D c in Object.FindObjectsByType<Collider2D>())
            {
                if (groundFilter.IsFilteringLayerMask(c.gameObject)) continue;
                if (c.isTrigger || c.bounds.size == Vector3.zero) continue;

                if (!any) bounds = c.bounds;
                else bounds.Encapsulate(c.bounds);
                any = true;
            }

            return bounds;
        }

        private static bool HitsStatic(Vector2 point, ContactFilter2D filter, List<Collider2D> hits,
            Dictionary<Collider2D, bool> trapOwned)
        {
            int count = Physics2D.OverlapPoint(point, filter, hits);

            for (int i = 0; i < count; i++)
            {
                Collider2D c = hits[i];
                if (!trapOwned.TryGetValue(c, out bool owned))
                {
                    owned = c.GetComponentInParent<Trap>() != null;
                    trapOwned[c] = owned;
                }

                if (!owned) return true;
            }

            return false;
        }

        private static Vector2 Snap(Vector2 v, System.Func<float, float> round)
        {
            return new Vector2(round(v.x / CellSize) * CellSize, round(v.y / CellSize) * CellSize);
        }

        private static ContactFilter2D Filter(LayerMask layers, bool includeTriggers)
        {
            return new ContactFilter2D { useLayerMask = true, layerMask = layers, useTriggers = includeTriggers };
        }
    }
}
