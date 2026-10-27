using UnityEngine;

public class RunnerController : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 7f;
    [SerializeField] private float jumpForce = 12f;
    [SerializeField] private int maxAirJumps = 1;

    [Header("Ground check")]
    [SerializeField] private Transform groundCheck;
    [SerializeField] private float groundCheckRadius = 0.15f;
    [SerializeField] private LayerMask groundLayer;

    private Rigidbody2D _rb;
    private IRunnerInput _input;
    private bool _jumpRequested;
    private int _airJumpsLeft;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _input = GetComponent<IRunnerInput>();
    }

    private void Update()
    {
        if (_input.JumpPressed)
            _jumpRequested = true;
    }

    private void FixedUpdate()
    {
        _rb.linearVelocity = new Vector2(_input.Move * moveSpeed, _rb.linearVelocity.y);

        bool grounded = IsGrounded() && _rb.linearVelocity.y <= 0.01f;
        if (grounded)
            _airJumpsLeft = maxAirJumps;

        if (_jumpRequested)
        {
            if (grounded)
                Jump();
            else if (_airJumpsLeft > 0)
            {
                Jump();
                _airJumpsLeft--;
            }
        }

        _jumpRequested = false;
    }

    private void Jump()
    {
        _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, jumpForce);
    }

    private bool IsGrounded()
    {
        return Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundLayer);
    }

    private void OnDrawGizmosSelected()
    {
        if (groundCheck == null) return;
        Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
    }
}