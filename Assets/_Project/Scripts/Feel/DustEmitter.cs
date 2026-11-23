using UnityEngine;

namespace Deathrun
{
    // Por-pamacsok egy közös részecskerendszerből (landolás, ugrás, csúszás).
    [RequireComponent(typeof(ParticleSystem))]
    public class DustEmitter : MonoBehaviour
    {
        [SerializeField] private Vector2 size = new Vector2(0.12f, 0.28f);
        [SerializeField] private float spread = 50f;

        private static DustEmitter _active;
        private ParticleSystem _particles;

        private void Awake() => _particles = GetComponent<ParticleSystem>();

        private void OnEnable() => _active = this;

        private void OnDisable()
        {
            if (_active == this) _active = null;
        }

        public static void Puff(Vector2 position, Vector2 direction, float speed, int count)
        {
            if (_active != null) _active.Emit(position, direction, speed, count);
        }

        private void Emit(Vector2 position, Vector2 direction, float speed, int count)
        {
            var dust = new ParticleSystem.EmitParams { position = position, applyShapeToPosition = false };
            for (int i = 0; i < count; i++)
            {
                Vector2 dir = Quaternion.Euler(0f, 0f, Random.Range(-spread, spread)) * direction.normalized;
                dust.velocity = dir * speed * Random.Range(0.4f, 1f);
                dust.startSize = Random.Range(size.x, size.y);
                _particles.Emit(dust, 1);
            }
        }
    }
}
