using UnityEngine;

namespace Deathrun
{
    public class TrapActivator : MonoBehaviour
    {
        [SerializeField] private float range = 1.5f;

        private IActivatorInput _input;
        private Trap[] _traps;

        private void Awake()
        {
            _input = GetComponent<IActivatorInput>();
        }

        private void Start()
        {
            _traps = FindObjectsByType<Trap>();
        }

        private void Update()
        {
            if (!_input.ActivatePressed) return;

            Trap nearest = FindNearestUsableTrap();
            if (nearest != null)
                nearest.Activate();
        }

        internal Trap FindNearestUsableTrap()
        {
            if (!isActiveAndEnabled || _traps == null) return null;

            Trap best = null;
            float bestDistance = range;

            foreach (Trap trap in _traps)
            {
                if (!trap.CanActivate) continue;

                float distance = Vector2.Distance(transform.position, trap.ButtonPosition);
                if (distance <= bestDistance)
                {
                    best = trap;
                    bestDistance = distance;
                }
            }

            return best;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, range);
        }
    }
}
