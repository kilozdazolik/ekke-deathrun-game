using UnityEngine;

namespace Deathrun
{
    public class KillZone : MonoBehaviour
    {
        [SerializeField] private DeathCause cause = DeathCause.Generic;

        private Collider2D _collider;

        private void Awake()
        {
            _collider = GetComponent<Collider2D>();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            RunnerHealth health = other.GetComponentInParent<RunnerHealth>();
            if (health != null)
                health.Kill(cause, _collider);
        }
    }
}
