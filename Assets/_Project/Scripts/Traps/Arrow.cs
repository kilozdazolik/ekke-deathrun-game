using UnityEngine;

namespace Deathrun
{
    // Repülés közben veszélyes. A hegy a terepen áll meg, találatnál pedig a futóval mozog tovább.
    [RequireComponent(typeof(Collider2D))]
    public class Arrow : MonoBehaviour
    {
        private Collider2D _collider;
        private SpriteRenderer[] _renderers;
        private readonly RaycastHit2D[] _groundHit = new RaycastHit2D[1];
        private Vector2 _previousTip;
        private float _tipLength;
        private bool _launched;

        public bool HasStopped { get; private set; }

        public void Init()
        {
            _collider = GetComponent<Collider2D>();
            _renderers = GetComponentsInChildren<SpriteRenderer>(true);
            _tipLength = _collider is BoxCollider2D box
                ? box.size.x * Mathf.Abs(transform.lossyScale.x) * 0.5f
                : _collider.bounds.extents.x;
        }

        public void Fly(Vector2 origin, Vector2 position, Vector2 velocity, ContactFilter2D ground)
        {
            if (!_launched)
            {
                _previousTip = origin;
                _launched = true;
                Show(true);
            }

            Vector2 direction = velocity.normalized;
            Vector2 tip = position + direction * _tipLength;
            transform.right = direction;
            if (Physics2D.Linecast(_previousTip, tip, ground, _groundHit) > 0)
            {
                transform.position = _groundHit[0].point - direction * _tipLength;
                Stick();
                return;
            }

            transform.position = position;
            _previousTip = tip;
        }

        public void Expire()
        {
            HasStopped = true;
            Show(false);
        }

        public void Hide(Transform owner)
        {
            transform.SetParent(owner, true);
            HasStopped = false;
            _launched = false;
            Show(false);
        }

        private void Show(bool on)
        {
            _collider.enabled = on;
            foreach (SpriteRenderer r in _renderers)
                r.enabled = on;
        }

        private void Stick()
        {
            HasStopped = true;
            _collider.enabled = false;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (HasStopped) return;

            RunnerHealth health = other.GetComponentInParent<RunnerHealth>();
            if (health == null || !health.IsAlive) return;

            health.Kill(DeathCause.Pierce, _collider);
            StickInto(health);
        }

        // a halott futó legközelebbi testrészébe áll, és azzal együtt mozog tovább
        private void StickInto(RunnerHealth health)
        {
            Rigidbody2D root = health.GetComponent<Rigidbody2D>();
            Rigidbody2D nearest = null;
            float best = float.MaxValue;

            foreach (Rigidbody2D part in health.GetComponentsInChildren<Rigidbody2D>())
            {
                if (part == root) continue;

                float distance = (part.position - (Vector2)transform.position).sqrMagnitude;
                if (distance < best)
                {
                    best = distance;
                    nearest = part;
                }
            }

            Stick();
            if (nearest != null) transform.SetParent(nearest.transform, true);
        }
    }
}
