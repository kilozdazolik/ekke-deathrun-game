using UnityEngine;

public class KillZone : MonoBehaviour
{
    private void OnTriggerEnter2D(Collider2D other)
    {
        RunnerHealth health = other.GetComponentInParent<RunnerHealth>();
        if (health != null)
            health.Kill();
    }
}