using UnityEngine;

namespace Deathrun
{
    public static class SensorCast
    {
        public static readonly Color HitColor = Color.green;
        public static readonly Color MissColor = Color.red;
        public static readonly Color DeadlyColor = Color.magenta;
        public static readonly Color ArmedColor = new Color(1f, 0.5f, 0f);

        // Közös, újrahasznosított tömb, hogy a sugárvetés ne foglaljon memóriát.
        // A botok egymás után, egy szálon számolnak, ezért nem írják felül egymásét.
        private static readonly RaycastHit2D[] Hits = new RaycastHit2D[8];

        public static bool Nearest(Vector2 origin, Vector2 direction, float distance,
            ContactFilter2D filter, out RaycastHit2D nearest)
        {
            int count = Physics2D.Raycast(origin, direction, filter, Hits, distance);

            nearest = default;
            float best = float.MaxValue;

            for (int i = 0; i < count; i++)
            {
                if (Hits[i].distance < best)
                {
                    best = Hits[i].distance;
                    nearest = Hits[i];
                }
            }

            return count > 0;
        }

        public static Color ColorFor(bool hit, bool deadly)
        {
            if (!hit) return MissColor;
            return deadly ? DeadlyColor : HitColor;
        }
    }
}
