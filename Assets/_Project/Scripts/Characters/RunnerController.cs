using UnityEngine;

public enum RunnerState { Normal, Crouching, Sliding }
public class RunnerController : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 7f;
    [SerializeField] private float jumpForce = 12f;
    [SerializeField] private int maxAirJumps = 1;

    [Header("Ground check")]
    [SerializeField] private Transform groundCheck;
    [SerializeField] private float groundCheckRadius = 0.15f;
    [SerializeField] private LayerMask groundLayer;
    
    [Header("Crouch")]
    [SerializeField] private CapsuleCollider2D bodyCollider;
    [SerializeField] private Transform visual;
    [SerializeField] private Transform ceilingCheck;
    [SerializeField] private float crouchSpeed = 3f;
    [SerializeField] private float standHeight = 1.8f;
    [SerializeField] private float crouchHeight = 0.9f;
    
    [Header("Slide")]
    [SerializeField] private float slideStartSpeed = 5f;    // ennél gyorsabb futásból indul csúszás
    [SerializeField] private float slideBoost = 1.2f;       // indításkor egy kis extra lendület
    [SerializeField] private float slideDeceleration = 6f;  // ennyivel lassul másodpercenként

    private float _slideSpeed;
    private float _slideDirection;
    private RunnerState _state = RunnerState.Normal;
    private Vector3 _visualStandScale;
    private Rigidbody2D _rb;
    private IRunnerInput _input;
    private bool _jumpRequested;
    private int _airJumpsLeft;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _input = GetComponent<IRunnerInput>();
        _visualStandScale = visual.localScale;
    }

    private void Update()
    {
        if (_input.JumpPressed)
            _jumpRequested = true;
    }

    private void FixedUpdate()
    {
        bool grounded = IsGrounded() && _rb.linearVelocity.y <= 0.01f;
        if (grounded)
            _airJumpsLeft = maxAirJumps;

        UpdateState(grounded);

        if (_state == RunnerState.Sliding)
            _rb.linearVelocity = new Vector2(_slideDirection * _slideSpeed, _rb.linearVelocity.y);
        else
        {
            float speed = _state == RunnerState.Crouching ? crouchSpeed : moveSpeed;
            _rb.linearVelocity = new Vector2(_input.Move * speed, _rb.linearVelocity.y);
        }

        if (_jumpRequested && _state == RunnerState.Normal)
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
    
    private void UpdateState(bool grounded)
    {
        if (_input.SlideHeld && grounded && _state == RunnerState.Normal)
        {
            float currentSpeed = Mathf.Abs(_rb.linearVelocity.x);

            if (currentSpeed >= slideStartSpeed)
            {
                _slideSpeed = currentSpeed * slideBoost;
                _slideDirection = Mathf.Sign(_rb.linearVelocity.x);
                SetState(RunnerState.Sliding);
            }
            else
                SetState(RunnerState.Crouching);
        }
        else if (_state == RunnerState.Sliding)
        {
            _slideSpeed -= slideDeceleration * Time.fixedDeltaTime;
            if (_slideSpeed <= crouchSpeed)
                SetState(RunnerState.Crouching);
        }

        if (!_input.SlideHeld && _state != RunnerState.Normal && CanStandUp())
            SetState(RunnerState.Normal);
    }

    private void SetState(RunnerState newState)
    {
        _state = newState;
        float height = newState == RunnerState.Normal ? standHeight : crouchHeight;

        bodyCollider.size = new Vector2(bodyCollider.size.x, height);
        bodyCollider.offset = new Vector2(0, (height - standHeight) / 2f);

        visual.localScale = new Vector3(_visualStandScale.x, _visualStandScale.y * height / standHeight, 1);
        visual.localPosition = new Vector3(0, bodyCollider.offset.y, 0);
    }

    private bool CanStandUp()
    {
        return !Physics2D.OverlapCircle(ceilingCheck.position, 0.25f, groundLayer);
    }
}