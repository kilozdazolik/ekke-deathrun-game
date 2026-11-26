using UnityEngine;

namespace Deathrun
{
    // A nyílvető eltérő kezdősebességű nyilakat lő, amelyeket menet közben a gravitáció húz le.
    public class ArrowTrap : Trap
    {
        [SerializeField] private Transform muzzle;
        [SerializeField] private Arrow[] arrows;
        [SerializeField] private Vector2 direction = Vector2.left;
        [Tooltip("Typical travel distance used by the bot to estimate the danger area.")]
        [SerializeField] private float range = 10f;
        [Min(0.01f)]
        [SerializeField] private float speed = 14f;
        [SerializeField] private float interval = 0.3f;
        [Range(0f, 0.5f)]
        [SerializeField] private float speedVariation = 0.18f;
        [Min(0.01f)]
        [SerializeField] private float gravityScale = 0.5f;
        [Min(0.25f)]
        [SerializeField] private float maxFlightTime = 2.5f;

        private float[] _shotSpeeds;
        private ContactFilter2D _ground;
        private Vector2 _launchPosition;
        private Vector2 _launchDirection;
        private Vector2 _gravity;

        private float EstimatedFlightTime => Mathf.Min(maxFlightTime, range / speed * 1.2f);
        private float EstimatedDuration => interval * (arrows.Length - 1) + EstimatedFlightTime;

        public override bool IsDangerous
        {
            get
            {
                if (float.IsNegativeInfinity(ActivationTime)) return false;
                foreach (Arrow arrow in arrows)
                    if (!arrow.HasStopped) return true;
                return false;
            }
        }

        public override float TimeUntilSafe => IsDangerous ? Mathf.Max(Time.fixedDeltaTime, EstimatedDuration - Elapsed) : 0f;
        public override float StrikeDelay => EstimatedFlightTime * 0.5f;
        public override bool Sweeps => true;

        private void Awake()
        {
            _shotSpeeds = new float[arrows.Length];
            _ground.SetLayerMask(LayerMask.GetMask("Ground"));
            _ground.useTriggers = false;
            foreach (Arrow arrow in arrows)
                arrow.Init();
            _ = DangerBounds;
            OnReset();
        }

        protected override void OnActivate()
        {
            _launchPosition = muzzle.position;
            _launchDirection = direction.normalized;
            _gravity = Physics2D.gravity * gravityScale;
            // A lövés sebessége egyszer sorsolódik, és az elsütési időből újra előállítható.
            int seed = unchecked(Mathf.RoundToInt(ActivationTime * 1000f) * 397 ^
                Mathf.RoundToInt(_launchPosition.x * 100f));
            var random = new System.Random(seed);
            for (int i = 0; i < arrows.Length; i++)
            {
                arrows[i].Hide(transform);
                _shotSpeeds[i] = speed * Mathf.Lerp(1f - speedVariation, 1f + speedVariation, (float)random.NextDouble());
            }
        }

        protected override void OnReset()
        {
            foreach (Arrow arrow in arrows)
                arrow.Hide(transform);
        }

        private void FixedUpdate()
        {
            if (float.IsNegativeInfinity(ActivationTime)) return;

            float volleyTime = Time.fixedTime - ActivationTime;
            for (int i = 0; i < arrows.Length; i++)
            {
                Arrow arrow = arrows[i];
                float t = volleyTime - i * interval;
                if (t < 0f || arrow.HasStopped) continue;
                if (t >= maxFlightTime)
                {
                    arrow.Expire();
                    continue;
                }

                Vector2 initialVelocity = _launchDirection * _shotSpeeds[i];
                Vector2 position = _launchPosition + initialVelocity * t + _gravity * (0.5f * t * t);
                arrow.Fly(_launchPosition, position, initialVelocity + _gravity * t, _ground);
            }
        }

        // A bot számára a lövés várható tartománya, a sebesség szórásával és az eséssel együtt.
        protected override Bounds ComputeDangerBounds()
        {
            Vector2 start = muzzle.position;
            float t = EstimatedFlightTime;
            Vector2 end = start + direction.normalized * (speed * (1f + speedVariation) * t) +
                Physics2D.gravity * (gravityScale * 0.5f * t * t);
            float height = arrows.Length > 0 ? ColliderBounds(arrows[0].transform).size.y : 0f;
            var bounds = new Bounds(start, new Vector3(0f, height));
            bounds.Encapsulate(new Bounds(end, new Vector3(0f, height)));
            return bounds;
        }
    }
}
