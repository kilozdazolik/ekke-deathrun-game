using UnityEngine;

namespace Deathrun
{
    [RequireComponent(typeof(BoxCollider2D))]
    public class FinishLine : MonoBehaviour
    {
        public event System.Action<RunnerHealth> RunnerFinished;

        private void Reset()
        {
            GetComponent<BoxCollider2D>().isTrigger = true;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            RunnerHealth health = other.GetComponentInParent<RunnerHealth>();
            if (health != null && health.IsAlive)
                RunnerFinished?.Invoke(health);
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = Color.green;
            Bounds b = GetComponent<BoxCollider2D>().bounds;
            Gizmos.DrawWireCube(b.center, b.size);
        }
    }
}
