using UnityEngine;

namespace Deathrun
{
    public class KillZone : MonoBehaviour
    {
        [SerializeField] private DeathCause cause = DeathCause.Generic;
        [SerializeField] private bool runnersOnly;

        private Collider2D _collider;

        private void Awake()
        {
            _collider = GetComponent<Collider2D>();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            RunnerHealth health = other.GetComponentInParent<RunnerHealth>();
            if (health == null || runnersOnly && health.GetComponent<TrapActivator>() != null) return;

            health.Kill(cause, _collider);
        }
    }
}
