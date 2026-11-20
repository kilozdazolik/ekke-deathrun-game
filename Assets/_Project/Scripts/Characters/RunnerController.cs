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

    private RunnerMotorState _motor;
    private Vector3 _visualStandScale;
    private Rigidbody2D _rb;
    private IRunnerInput _input;
    private bool _jumpRequested;

    // --- kifelé látható állapot (az animátornak) ---
    public RunnerState State => _motor.State;
    public bool IsGrounded => _motor.IsGrounded;
    public bool IsOnWall => _motor.IsOnWall;
    public int WallSide => _motor.WallSide;
    public Vector2 Velocity => _rb.linearVelocity;
    public int AirJumpsLeft => _motor.AirJumpsLeft;
    public MovementSettings Settings => settings;
    public RunnerShape Shape { get; private set; }

    // a teljes mozgásállapot a bot szimulációjának, a fizika utáni valódi sebességgel
    public RunnerMotorState MotorState
    {
        get
        {
            RunnerMotorState state = _motor;
            state.Velocity = _rb.linearVelocity;
            return state;
        }
    }

    private void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _input = GetComponent<IRunnerInput>();

        // érthető hibaüzenet NullReferenceException helyett, ha kimaradt az asset bekötése
        if (settings == null)
            Debug.LogError($"{name}: nincs beállítva a MovementSettings a RunnerControlleren.", this);

        if (visual != null)
            _visualStandScale = visual.localScale;

        Shape = new RunnerShape
        {
            Width = bodyCollider.size.x,
            GroundCheck = groundCheck.localPosition,
            WallCheckLeft = wallCheckLeft.localPosition,
            WallCheckRight = wallCheckRight.localPosition,
            CeilingCheck = ceilingCheck.localPosition
        };
    }

    private void Update()
    {
        if (_input.JumpPressed)
            _jumpRequested = true;
    }

    private void FixedUpdate()
    {
        RunnerState previousState = _motor.State;
        _motor.Velocity = _rb.linearVelocity;

        RunnerMotorInput input = new RunnerMotorInput
        {
            Move = _input.Move,
            Jump = _jumpRequested,
            SlideHeld = _input.SlideHeld
        };

        RunnerContacts contacts = new RunnerContacts
        {
            TouchingGround = CheckGrounded(),
            WallSide = GetWallSide(),
            CanStandUp = CanStandUp()
        };

        RunnerMotor.Step(ref _motor, input, contacts, settings, Time.fixedDeltaTime);

        _rb.linearVelocity = _motor.Velocity;
        if (_motor.State != previousState)
            ApplyColliderHeight(_motor.State);

        _jumpRequested = false;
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

    private void ApplyColliderHeight(RunnerState newState)
    {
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