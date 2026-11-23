using UnityEngine;

namespace Deathrun
{
    // Felhúzott inga (a végén például fűrész): elsütéskor lezuhan, átlendül a másik oldalra, és visszajön.
    // A szög csak az elsütés óta eltelt időtől függ.
    public class PendulumTrap : Trap
    {
        [SerializeField] private Transform pivot;
        // a függőlegestől mért kiinduló szög; pozitív = balra felhúzva
        [SerializeField] private float raisedAngle = 100f;
        // egy átlendülés ideje az egyik oldalról a másikra
        [SerializeField] private float swingTime = 0.9f;
        // páros számnál visszaér a kiinduló helyére
        [SerializeField] private int passes = 2;

        private float Duration => swingTime * passes;

        public override bool IsDangerous => Elapsed < Duration;
        public override float TimeUntilSafe => Mathf.Max(0f, Duration - Elapsed);
        // a legalsó pontig (a StrikeX-ig) félút
        public override float StrikeDelay => swingTime * 0.5f;
        public override bool Sweeps => true;

        private void Awake()
        {
            _ = DangerBounds;
            SetAngle(raisedAngle);
            SetCollidersEnabled(pivot, false);
        }

        protected override void OnActivate() => SetCollidersEnabled(pivot, true);

        protected override void OnReset()
        {
            SetAngle(raisedAngle);
            SetCollidersEnabled(pivot, false);
        }

        private void Update()
        {
            if (float.IsNegativeInfinity(ActivationTime)) return;

            float t = Mathf.Min(Elapsed, Duration);
            SetAngle(raisedAngle * Mathf.Cos(Mathf.PI * t / swingTime));
            if (!IsDangerous) SetCollidersEnabled(pivot, false);
        }

        private void SetAngle(float angle) => pivot.localRotation = Quaternion.Euler(0f, 0f, -angle);

        // A colliderek (a fűrész) körpályán mozognak a pivot körül; a távolságuk forgatástól független.
        protected override Bounds ComputeDangerBounds()
        {
            Vector2 center = pivot.position;
            Bounds parts = ColliderBounds(pivot);
            float reach = Vector2.Distance(center, parts.center);
            float radius = Mathf.Max(parts.extents.x, parts.extents.y);

            float side = reach * Mathf.Sin(Mathf.Min(raisedAngle, 90f) * Mathf.Deg2Rad) + radius;
            float bottom = center.y - reach - radius;
            float top = center.y - reach * Mathf.Cos(raisedAngle * Mathf.Deg2Rad) + radius;

            var bounds = new Bounds();
            bounds.SetMinMax(new Vector3(center.x - side, bottom), new Vector3(center.x + side, top));
            return bounds;
        }
    }
}
