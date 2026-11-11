using UnityEngine;

public enum RunnerState { Normal, Crouching, Sliding }

public class RunnerController : MonoBehaviour, IRunnerView
{
    // a hangolható értékek (sebesség, ugrás, csúszás, fal) mind ebben az assetben vannak
    [SerializeField] private MovementSettings settings;

    [Header("Ground check")]
    [SerializeField] private Transform groundCheck;
    [SerializeField] private LayerMask groundLayer;

    [Header("Crouch")]
    [SerializeField] private CapsuleCollider2D bodyCollider;
    // opcionális, a stickmannél üresen hagyjuk
    [SerializeField] private Transform visual;
    [SerializeField] private Transform ceilingCheck;

    [Header("Wall")]
    [SerializeField] private Transform wallCheckLeft;
    [SerializeField] private Transform wallCheckRight;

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
    public MovementSettings Settings => settings;
    

    private void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _input = GetComponent<IRunnerInput>();

        // érthető hibaüzenet NullReferenceException helyett, ha kimaradt az asset bekötése
        if (settings == null)
            Debug.LogError($"{name}: nincs beállítva a MovementSettings a RunnerControlleren.", this);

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
            _airJumpsLeft = settings.MaxAirJumps;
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
            float speed = _state == RunnerState.Crouching ? settings.CrouchSpeed : settings.MoveSpeed;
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
            if (_wallTime < settings.WallFreeFallTime)
            {
                float maxFallSpeed = settings.WallSlideSpeedOverTime.Evaluate(_wallTime);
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
                Jump(settings.JumpForce * settings.SlideJumpMultiplier);
            }
            else if (grounded)
                Jump(settings.JumpForce);
            else if (onWall)
            {
                _rb.linearVelocity = new Vector2(-wallSide * settings.WallJumpForce.x, settings.WallJumpForce.y);
                _carriedSpeed = -wallSide * settings.WallJumpForce.x;
                _wallJumpLockTimer = settings.WallJumpControlLock;
                _airJumpsLeft = settings.MaxAirJumps;
            }
            else if (_airJumpsLeft > 0)
            {
                Jump(settings.JumpForce);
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
        return Physics2D.OverlapCircle(groundCheck.position, settings.GroundCheckRadius, groundLayer);
    }

    private int GetWallSide()
    {
        if (Physics2D.OverlapCircle(wallCheckLeft.position, settings.WallCheckRadius, groundLayer)) return -1;
        if (Physics2D.OverlapCircle(wallCheckRight.position, settings.WallCheckRadius, groundLayer)) return 1;
        return 0;
    }

    private bool CanStandUp()
    {
        return !Physics2D.OverlapCircle(ceilingCheck.position, settings.CeilingCheckRadius, groundLayer);
    }

    private void UpdateState(bool grounded)
    {
        if (_input.SlideHeld && grounded && _state == RunnerState.Normal)
        {
            float currentSpeed = Mathf.Abs(_rb.linearVelocity.x);

            if (currentSpeed >= settings.SlideStartSpeed)
            {
                _slideSpeed = currentSpeed * settings.SlideBoost;
                _slideDirection = Mathf.Sign(_rb.linearVelocity.x);
                SetState(RunnerState.Sliding);
            }
            else
                SetState(RunnerState.Crouching);
        }
        else if (_state == RunnerState.Sliding)
        {
            _slideSpeed -= settings.SlideDeceleration * Time.fixedDeltaTime;
            if (_slideSpeed <= settings.CrouchSpeed)
                SetState(RunnerState.Crouching);
        }

        if (!_input.SlideHeld && _state != RunnerState.Normal && CanStandUp())
            SetState(RunnerState.Normal);
    }

    private void SetState(RunnerState newState)
    {
        _state = newState;
        float height = newState == RunnerState.Normal ? settings.StandHeight : settings.CrouchHeight;

        bodyCollider.size = new Vector2(bodyCollider.size.x, height);
        bodyCollider.offset = new Vector2(0, (height - settings.StandHeight) / 2f);

        if (visual != null)
        {
            visual.localScale = new Vector3(_visualStandScale.x, _visualStandScale.y * height / settings.StandHeight, 1);
            visual.localPosition = new Vector3(0, bodyCollider.offset.y, 0);
        }
    }

    private void OnDrawGizmosSelected()
    {
        // az Editorban az asset bekötése előtt is lefut, ilyenkor nincs mit rajzolni
        if (settings == null) return;

        if (groundCheck != null) Gizmos.DrawWireSphere(groundCheck.position, settings.GroundCheckRadius);
        if (wallCheckLeft != null) Gizmos.DrawWireSphere(wallCheckLeft.position, settings.WallCheckRadius);
        if (wallCheckRight != null) Gizmos.DrawWireSphere(wallCheckRight.position, settings.WallCheckRadius);
    }
}