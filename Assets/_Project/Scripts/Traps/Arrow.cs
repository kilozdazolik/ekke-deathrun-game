using UnityEngine;

namespace Deathrun
{
    // Az ArrowTrap egy nyila: repülés közben öl, utána beleáll a futóba vagy a falba.
    [RequireComponent(typeof(Collider2D))]
    public class Arrow : MonoBehaviour
    {
        private Collider2D _collider;
        private SpriteRenderer[] _renderers;

        public bool IsStuck { get; private set; }

        public void Init()
        {
            _collider = GetComponent<Collider2D>();
            _renderers = GetComponentsInChildren<SpriteRenderer>(true);
        }

        public void Fly(Vector2 position, Vector2 direction)
        {
            if (!_collider.enabled) Show(true);

            transform.position = position;
            transform.right = direction;
        }

        public void StickInWall(Vector2 position)
        {
            transform.position = position;
            Stick();
        }

        public void Hide(Transform owner)
        {
            transform.SetParent(owner, true);
            IsStuck = false;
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
            IsStuck = true;
            _collider.enabled = false;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (IsStuck) return;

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
