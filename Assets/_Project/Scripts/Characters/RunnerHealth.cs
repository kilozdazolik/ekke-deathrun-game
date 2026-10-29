using UnityEngine;
using UnityEngine.InputSystem;

public class RunnerHealth : MonoBehaviour
{
    public event System.Action<RunnerHealth> Died;
    public bool IsAlive { get; private set; } = true;

    [SerializeField] private RunnerController controller;
    [SerializeField] private StickmanRagdoll ragdoll;

    private Rigidbody2D _rb;
    private Vector3 _spawnPosition;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _spawnPosition = transform.position;
    }

    public void Kill()
    {
        if (!IsAlive) return;
        IsAlive = false;

        controller.enabled = false;
        Vector2 deathVelocity = _rb.linearVelocity;   // a lendületet átadjuk a ragdollnak
        _rb.linearVelocity = Vector2.zero;
        _rb.simulated = false;

        ragdoll.Activate(deathVelocity);
        Died?.Invoke(this);
    }

    public void Respawn()
    {
        transform.position = _spawnPosition;
        _rb.simulated = true;
        _rb.linearVelocity = Vector2.zero;
        ragdoll.ResetPose();
        controller.enabled = true;
        IsAlive = true;
    }

    // IDEIGLENES: teszteléshez R-rel újraéled. Később a GameManager intézi.
    private void Update()
    {
        if (!IsAlive && Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
            Respawn();
    }
}