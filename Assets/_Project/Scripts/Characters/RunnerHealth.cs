using UnityEngine;
using UnityEngine.InputSystem;

public class RunnerHealth : MonoBehaviour
{
    public event System.Action<RunnerHealth> Died;
    public bool IsAlive { get; private set; } = true;

    [SerializeField] private RunnerController controller;
    [SerializeField] private SpriteRenderer visualRenderer;

    private Rigidbody2D _rb;
    private Vector3 _spawnPosition;
    private Color _aliveColor;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _spawnPosition = transform.position;
        _aliveColor = visualRenderer.color;
    }

    public void Kill()
    {
        if (!IsAlive) return;                
        IsAlive = false;

        controller.enabled = false;          
        _rb.linearVelocity = Vector2.zero;
        _rb.simulated = false;               
        visualRenderer.color = Color.red;

        Died?.Invoke(this);
    }

    public void Respawn()
    {
        transform.position = _spawnPosition;
        _rb.simulated = true;
        _rb.linearVelocity = Vector2.zero;
        visualRenderer.color = _aliveColor;
        controller.enabled = true;
        IsAlive = true;
    }

    private void Update()
    {
        if (!IsAlive && Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
            Respawn();
    }
}