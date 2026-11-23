using UnityEngine;

namespace Deathrun
{
    // Kétágú penge egy tengelyen: nyugalomban vízszintesen áll (nem öl), elsütéskor felpörög,
    // néhányat fordul, és lelassulva visszaáll a kiinduló helyzetébe.
    public class SpinningBladeTrap : Trap
    {
        [SerializeField] private Transform hub;
        [SerializeField] private float duration = 3f;
        // egész szám, így a végén ugyanott áll meg, ahonnan indult
        [SerializeField] private int turns = 4;
        // ennyi idő múlva söpör először a futók magasságában
        [SerializeField] private float strikeDelay = 0.5f;

        private float _restAngle;

        public override bool IsDangerous => Elapsed < duration;
        public override float TimeUntilSafe => Mathf.Max(0f, duration - Elapsed);
        public override float StrikeDelay => strikeDelay;
        public override bool Sweeps => true;

        private void Awake()
        {
            _restAngle = hub.localEulerAngles.z;
            _ = DangerBounds;
            SetCollidersEnabled(hub, false);
        }

        protected override void OnActivate() => SetCollidersEnabled(hub, true);

        protected override void OnReset()
        {
            hub.localRotation = Quaternion.Euler(0f, 0f, _restAngle);
            SetCollidersEnabled(hub, false);
        }

        private void Update()
        {
            if (float.IsNegativeInfinity(ActivationTime)) return;

            // lassan indul, középen a leggyorsabb, lassan áll meg
            float progress = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(Elapsed / duration));
            hub.localRotation = Quaternion.Euler(0f, 0f, _restAngle - turns * 360f * progress);
            if (!IsDangerous) SetCollidersEnabled(hub, false);
        }

        // a penge végei által leírt kör befoglaló négyzete
        protected override Bounds ComputeDangerBounds()
        {
            Bounds parts = ColliderBounds(hub);
            Vector2 center = hub.position;
            float reach = 0f;
            foreach (Vector2 corner in new[] { (Vector2)parts.min, (Vector2)parts.max, new Vector2(parts.min.x, parts.max.y), new Vector2(parts.max.x, parts.min.y) })
                reach = Mathf.Max(reach, Vector2.Distance(center, corner));

            return new Bounds(center, new Vector3(reach * 2f, reach * 2f));
        }
    }
}
