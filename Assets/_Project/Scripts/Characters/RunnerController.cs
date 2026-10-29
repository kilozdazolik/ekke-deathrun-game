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
    [SerializeField] private Transform visual;   // opcionális, a stickmannél üresen hagyjuk
    [SerializeField] private Transform ceilingCheck;
    [SerializeField] private float crouchSpeed = 3f;
    [SerializeField] private float standHeight = 1.8f;
    [SerializeField] private float crouchHeight = 0.9f;

    [Header("Slide")]
    [SerializeField] private float slideStartSpeed = 5f;
    [SerializeField] private float slideBoost = 1.2f;
    [SerializeField] private float slideDeceleration = 6f;
    [SerializeField] private float slideJumpMultiplier = 0.75f;

    [Header("Wall")]
    [SerializeField] private Transform wallCheckLeft;
    [SerializeField] private Transform wallCheckRight;
    [SerializeField] private float wallCheckRadius = 0.1f;
    [SerializeField] private AnimationCurve wallSlideSpeedOverTime = new AnimationCurve(
        new Keyframe(0f, 0f), new Keyframe(1.5f, 0f),
        new Keyframe(2f, 2f), new Keyframe(3f, 4f), new Keyframe(5f, 10f));
    [SerializeField] private float wallFreeFallTime = 5f;
    [SerializeField] private Vector2 wallJumpForce = new Vector2(8f, 12f);
    [SerializeField] private float wallJumpControlLock = 0.2f;

    private float _wallTime;
    private float _wallJumpLockTimer;
    private float _carriedSpeed;
    private float _slideSpeed;
    private float _slideDirection;
    private RunnerState _state = RunnerState.Normal;
    private Vector3 _visualStandScale;
    private Rigidbody2D _rb;
    private IRunnerInput _input;
    private bool _jumpRequested;
    private int _airJumpsLeft;

    // --- kifelé látható állapot (az animátornak) ---
    public RunnerState State => _state;
    public bool IsGrounded { get; private set; }
    public bool IsOnWall { get; private set; }
    public int WallSide { get; private set; }
    public Vector2 Velocity => _rb.linearVelocity;
    public int AirJumpsLeft => _airJumpsLeft;
    

    private void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _input = GetComponent<IRunnerInput>();
        if (visual != null)
            _visualStandScale = visual.localScale;
    }

    private void Update()
    {
        if (_input.JumpPressed)
            _jumpRequested = true;
    }

    private void FixedUpdate()
    {
        bool grounded = CheckGrounded() && _rb.linearVelocity.y <= 0.01f;
        if (grounded)
        {
            _airJumpsLeft = maxAirJumps;
            _carriedSpeed = 0f;
            _wallTime = 0f;
        }

        UpdateState(grounded);

        int wallSide = GetWallSide();
        bool pushingIntoWall = wallSide != 0 && _input.Move != 0 && Mathf.Sign(_input.Move) == wallSide;
        bool onWall = !grounded && pushingIntoWall && _state == RunnerState.Normal;

        IsGrounded = grounded;
        IsOnWall = onWall;
        WallSide = wallSide;

        // --- vízszintes mozgás ---
        if (_state == RunnerState.Sliding)
            _rb.linearVelocity = new Vector2(_slideDirection * _slideSpeed, _rb.linearVelocity.y);
        else if (_wallJumpLockTimer > 0f)
            _wallJumpLockTimer -= Time.fixedDeltaTime;
        else
        {
            float speed = _state == RunnerState.Crouching ? crouchSpeed : moveSpeed;
            float inputSpeed = _input.Move * speed;

            bool pushingAgainst = _input.Move * _carriedSpeed < 0;
            if (_carriedSpeed != 0f && !pushingAgainst)
                _rb.linearVelocity = new Vector2(_carriedSpeed, _rb.linearVelocity.y);
            else
            {
                _carriedSpeed = 0f;
                _rb.linearVelocity = new Vector2(inputSpeed, _rb.linearVelocity.y);
            }
        }

        // --- falfogás: korlátozzuk az esés sebességét ---
        if (onWall)
        {
            _wallTime += Time.fixedDeltaTime;
            if (_wallTime < wallFreeFallTime)
            {
                float maxFallSpeed = wallSlideSpeedOverTime.Evaluate(_wallTime);
                if (_rb.linearVelocity.y < -maxFallSpeed)
                    _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, -maxFallSpeed);
            }
        }

        // --- ugrások ---
        bool canJumpFromState = _state == RunnerState.Normal
                             || (_state == RunnerState.Sliding && CanStandUp());

        if (_jumpRequested && canJumpFromState)
        {
            if (_state == RunnerState.Sliding)
            {
                _carriedSpeed = _slideDirection * _slideSpeed;
                SetState(RunnerState.Normal);
                Jump(jumpForce * slideJumpMultiplier);
            }
            else if (grounded)
                Jump(jumpForce);
            else if (onWall)
            {
                _rb.linearVelocity = new Vector2(-wallSide * wallJumpForce.x, wallJumpForce.y);
                _carriedSpeed = -wallSide * wallJumpForce.x;
                _wallJumpLockTimer = wallJumpControlLock;
                _airJumpsLeft = maxAirJumps;
            }
            else if (_airJumpsLeft > 0)
            {
                Jump(jumpForce);
                _airJumpsLeft--;
            }
        }

        _jumpRequested = false;
    }

    private void Jump(float force)
    {
        _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, force);
    }

    private bool CheckGrounded()
    {
        return Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundLayer);
    }

    private int GetWallSide()
    {
        if (Physics2D.OverlapCircle(wallCheckLeft.position, wallCheckRadius, groundLayer)) return -1;
        if (Physics2D.OverlapCircle(wallCheckRight.position, wallCheckRadius, groundLayer)) return 1;
        return 0;
    }

    private bool CanStandUp()
    {
        return !Physics2D.OverlapCircle(ceilingCheck.position, 0.25f, groundLayer);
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

        if (visual != null)
        {
            visual.localScale = new Vector3(_visualStandScale.x, _visualStandScale.y * height / standHeight, 1);
            visual.localPosition = new Vector3(0, bodyCollider.offset.y, 0);
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (groundCheck != null) Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
        if (wallCheckLeft != null) Gizmos.DrawWireSphere(wallCheckLeft.position, wallCheckRadius);
        if (wallCheckRight != null) Gizmos.DrawWireSphere(wallCheckRight.position, wallCheckRadius);
    }
}