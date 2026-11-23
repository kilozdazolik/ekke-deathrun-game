using UnityEngine;

namespace Deathrun
{
    // Falba rejtett nyílvető: elsütéskor sorozatban, vízszintesen lő. A nyíl a futóba áll bele,
    // vagy a hatótáv végén a falba. A nyilak helye csak az elsütés óta eltelt időtől függ.
    public class ArrowTrap : Trap
    {
        [SerializeField] private Transform muzzle;
        [SerializeField] private Arrow[] arrows;
        [SerializeField] private Vector2 direction = Vector2.left;
        // a csapda és a szemközti fal távolsága
        [SerializeField] private float range = 10f;
        [SerializeField] private float speed = 14f;
        [SerializeField] private float interval = 0.3f;

        private float FlightTime => range / speed;
        private float Duration => interval * (arrows.Length - 1) + FlightTime;

        public override bool IsDangerous => Elapsed < Duration;
        public override float TimeUntilSafe => Mathf.Max(0f, Duration - Elapsed);
        // a hatótáv közepéig (a StrikeX-ig) repül
        public override float StrikeDelay => FlightTime * 0.5f;
        public override bool Sweeps => true;

        private void Awake()
        {
            _ = DangerBounds;
            foreach (Arrow arrow in arrows)
                arrow.Init();
            OnReset();
        }

        protected override void OnActivate() { }

        protected override void OnReset()
        {
            foreach (Arrow arrow in arrows)
                arrow.Hide(transform);
        }

        private void Update()
        {
            if (float.IsNegativeInfinity(ActivationTime) || Elapsed > Duration + interval) return;

            Vector2 dir = direction.normalized;
            for (int i = 0; i < arrows.Length; i++)
            {
                Arrow arrow = arrows[i];
                float t = Elapsed - i * interval;
                if (t < 0f || arrow.IsStuck) continue;

                float distance = t * speed;
                if (distance >= range)
                    arrow.StickInWall((Vector2)muzzle.position + dir * range);
                else
                    arrow.Fly((Vector2)muzzle.position + dir * distance, dir);
            }
        }

        // a nyilak útja a torkolattól a szemközti falig
        protected override Bounds ComputeDangerBounds()
        {
            Vector2 start = muzzle.position;
            Vector2 end = start + direction.normalized * range;
            Bounds arrow = ColliderBounds(arrows[0].transform);
            float height = Mathf.Min(arrow.size.x, arrow.size.y);

            var bounds = new Bounds(start, new Vector3(0f, height));
            bounds.Encapsulate(new Bounds(end, new Vector3(0f, height)));
            return bounds;
        }
    }
}
