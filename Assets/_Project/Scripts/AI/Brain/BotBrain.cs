using UnityEngine;

// A bot irányítása: a szenzorok pillanatképéből a tervezővel dönt, és állapotgéppel hajtja végre.
[RequireComponent(typeof(BotSensors), typeof(BotIdentity))]
public class BotBrain : MonoBehaviour, IRunnerInput
{
    [SerializeField] private RuleBasedPlanner planner = new RuleBasedPlanner();

    [Header("Jump")]
    [SerializeField] private float jumpTimeout = 3f;
    // falon ennyit vár, mielőtt elrugaszkodik, hogy a futó tényleg megfogja a falat
    [SerializeField] private float wallGrabDelay = 0.1f;
    // A fal felé nyomott irány ennyi ideig marad az ugrás után: a falugráshoz ekkor még a falon kell lennie,
    // a sima levegőugráshoz pedig épp el kell engednie.
    [SerializeField] private float jumpHoldTime = 0.08f;

    [Header("Stuck")]
    [SerializeField] private float stuckCheckInterval = 1.5f;
    [SerializeField] private float stuckMinProgress = 0.3f;
    [SerializeField] private float backOffTime = 0.4f;
    [SerializeField] private float recoverySlideTime = 0.6f;

    public float Move { get; private set; }
    public bool SlideHeld { get; private set; }
    public bool JumpPressed => Time.frameCount == _jumpFrame;
    public BotState State { get; private set; }

    private IBotPlanner _planner;
    private BotSensors _sensors;
    private BotIdentity _identity;
    private RunnerController _controller;
    private RunnerHealth _health;
    private Rigidbody2D _body;

    private int _jumpFrame = -1;
    private float _stateStart;
    private float _stateDuration;

    private bool _airJumpPending;
    private bool _leftGround;
    private float _jumpMove;
    private float _jumpHoldMove;

    private float _nextProgressCheck;
    private float _progressMark;
    private int _recoveryStep;

    private float Elapsed => Time.time - _stateStart;
    private float Gravity => Mathf.Abs(Physics2D.gravity.y) * _body.gravityScale;

    private void Awake()
    {
        _planner = planner;
        _sensors = GetComponent<BotSensors>();
        _identity = GetComponent<BotIdentity>();
        _controller = GetComponent<RunnerController>();
        _health = GetComponent<RunnerHealth>();
        _body = GetComponent<Rigidbody2D>();
    }

    private void OnEnable()
    {
        if (_health != null) _health.Respawned += OnRespawned;
    }

    private void OnDisable()
    {
        if (_health != null) _health.Respawned -= OnRespawned;
    }

    private void Start()
    {
        BeginLife();
    }

    private void OnRespawned(RunnerHealth runner)
    {
        BeginLife();
    }

    private void BeginLife()
    {
        _planner.Begin(_identity.Profile, _identity.Random);
    }

    private void Update()
    {
        BotPerception p = _sensors.Perceived;

        if (!p.IsSensing)
        {
            Deactivate();
            return;
        }

        // visszaszámlálás alatt és a kör végén a GameManager kikapcsolja a mozgást
        if (!_controller.enabled)
        {
            Move = 0f;
            SlideHeld = false;
            ResetProgress(p);
            return;
        }

        if (State == BotState.Dead || State == BotState.Finished)
        {
            Enter(BotState.Run);
            ResetProgress(p);
        }

        switch (State)
        {
            case BotState.Run: UpdateRun(p); break;
            case BotState.Jump: UpdateJump(p); break;
            case BotState.Slide: UpdateTimed(p.Self.Facing); break;
            case BotState.Wait: UpdateTimed(0f); break;
            case BotState.WallHold: UpdateWallHold(p); break;
            case BotState.Stuck: UpdateTimed(-p.Self.Facing); break;
        }

        CheckProgress(p);
    }

    private void UpdateRun(BotPerception p)
    {
        Move = p.Self.Facing;

        if (p.Self.IsOnWall)
        {
            Enter(BotState.WallHold);
            return;
        }

        Execute(_planner.Plan(p, _controller.Settings, Gravity), p);
    }

    private void UpdateJump(BotPerception p)
    {
        Move = Elapsed < jumpHoldTime ? _jumpHoldMove : _jumpMove;

        if (!p.Self.IsGrounded) _leftGround = true;

        if (_airJumpPending && _leftGround && p.Self.Velocity.y <= 0f)
        {
            PressJump();
            _airJumpPending = false;
        }

        if (p.Self.IsOnWall && Elapsed > jumpHoldTime)
            Enter(BotState.WallHold);
        else if ((_leftGround && p.Self.IsGrounded) || Elapsed > _stateDuration)
            Enter(BotState.Run);
    }

    private void UpdateWallHold(BotPerception p)
    {
        if (!p.Self.IsOnWall)
        {
            Enter(BotState.Run);
            return;
        }

        int wallSide = p.Self.WallSide;
        Move = wallSide;
        if (Elapsed < wallGrabDelay) return;

        bool chimney = p.Walls.HasLeft && p.Walls.HasRight;

        // kéményben a szemközti falra ugrik, így cikcakkban mászik felfelé
        if (chimney)
            StartJump(false, wallSide, -wallSide);
        // egyetlen falnál elengedi, és levegőugrással próbál fölé jutni
        else if (p.Self.AirJumpsLeft > 0 && wallSide == p.Self.Facing)
            StartJump(false, 0f, p.Self.Facing);
    }

    private void UpdateTimed(float move)
    {
        Move = move;
        if (Elapsed >= _stateDuration)
            Enter(BotState.Run);
    }

    private void Execute(BotDecision decision, BotPerception p)
    {
        if (!decision.HasAction) return;

        switch (decision.Action)
        {
            case BotAction.Jump:
                StartJump(false, p.Self.Facing, p.Self.Facing);
                break;
            case BotAction.DoubleJump:
                StartJump(true, p.Self.Facing, p.Self.Facing);
                break;
            case BotAction.Slide:
                Enter(BotState.Slide, decision.Duration);
                break;
            case BotAction.Wait:
                Enter(BotState.Wait, decision.Duration);
                break;
        }
    }

    private void StartJump(bool airJump, float holdMove, float move)
    {
        Enter(BotState.Jump, jumpTimeout);
        _airJumpPending = airJump;
        _jumpHoldMove = holdMove;
        _jumpMove = move;
        PressJump();
    }

    // A RunnerController az Update-ben olvassa, a sorrendjük pedig nem garantált,
    // ezért a következő képkockára kérjük: akkor biztosan látja.
    private void PressJump()
    {
        _jumpFrame = Time.frameCount + 1;
    }

    private void Enter(BotState state, float duration = 0f)
    {
        State = state;
        _stateStart = Time.time;
        _stateDuration = duration;
        _leftGround = false;
        _airJumpPending = false;
        SlideHeld = state == BotState.Slide;
    }

    private void Deactivate()
    {
        bool alive = _health == null || _health.IsAlive;
        State = alive ? BotState.Finished : BotState.Dead;
        Move = 0f;
        SlideHeld = false;
        _airJumpPending = false;
    }

    private void CheckProgress(BotPerception p)
    {
        if (State == BotState.Wait || State == BotState.Stuck)
        {
            ResetProgress(p);
            return;
        }

        if (Time.time < _nextProgressCheck) return;

        float remaining = RemainingDistance(p);
        float progress = _progressMark - remaining;
        ResetProgress(p);

        if (progress >= stuckMinProgress)
        {
            _recoveryStep = 0;
            return;
        }

        Recover(p);
    }

    // sorban más-más kiutat próbál, amíg nem halad újra
    private void Recover(BotPerception p)
    {
        int facing = p.Self.Facing;

        switch (_recoveryStep % 4)
        {
            case 0: StartJump(false, facing, facing); break;
            case 1: StartJump(true, facing, facing); break;
            case 2: Enter(BotState.Stuck, backOffTime); break;
            case 3: Enter(BotState.Slide, recoverySlideTime); break;
        }

        _recoveryStep++;
    }

    private void ResetProgress(BotPerception p)
    {
        _progressMark = RemainingDistance(p);
        _nextProgressCheck = Time.time + stuckCheckInterval;
    }

    private static float RemainingDistance(BotPerception p)
    {
        return p.Target.HasTarget ? p.Target.HorizontalDistance : -p.Self.Position.x;
    }

    // a pályán lévő jelzők ritka felülírások, ha a tervező valahol rosszul döntene
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (State == BotState.Dead || State == BotState.Finished) return;

        BotHint hint = other.GetComponent<BotHint>();
        if (hint != null)
            Execute(new BotDecision(hint.Action, hint.Duration), _sensors.Perceived);
    }
}
