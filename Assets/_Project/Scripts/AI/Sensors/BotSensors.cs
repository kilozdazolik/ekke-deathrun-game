using UnityEngine;

// Lefuttatja a szenzorokat, és kitölti a pillanatképet. Csak észlel, döntést nem hoz.
public class BotSensors : MonoBehaviour
{
    [Header("Update")]
    // csak a sugárvető szenzorokra vonatkozik; a célpont és a saját állapot minden fizikai lépésben frissül
    [SerializeField] private float updateRateHz = 20f;

    [Header("Layers")]
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private LayerMask hazardLayer;

    [Header("Sensors")]
    [SerializeField] private GroundSensor ground = new GroundSensor();
    [SerializeField] private TerrainSensor terrain = new TerrainSensor();
    [SerializeField] private ObstacleSensor obstacle = new ObstacleSensor();
    [SerializeField] private WallPairSensor walls = new WallPairSensor();
    [SerializeField] private HazardSensor hazard = new HazardSensor();
    [SerializeField] private SuspiciousSpotSensor suspicious = new SuspiciousSpotSensor();

    public BotPerception Current { get; } = new BotPerception();

    private static int _spawnCounter;

    private readonly GoalSensor _goal = new GoalSensor();
    private readonly SelfSensor _self = new SelfSensor();
    private readonly HeadroomSensor _headroom = new HeadroomSensor();

    private ISensor[] _instantSensors;
    private ISensor[] _worldSensors;

    private BotSenseContext _ctx;
    private RunnerHealth _health;
    private float _phaseOffset;
    private float _nextWorldSenseTime;
    private bool _finished;

    private float Interval => 1f / Mathf.Max(updateRateHz, 1f);

    // Kikapcsolt domain reload mellett a statikus mező megmaradna két Play között.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSpawnCounter()
    {
        _spawnCounter = 0;
    }

    private void Reset()
    {
        groundLayer = LayerMask.GetMask("Ground");
        hazardLayer = LayerMask.GetMask("Hazard");
    }

    private void Awake()
    {
        RunnerController controller = GetComponent<RunnerController>();
        _health = GetComponent<RunnerHealth>();

        _ctx = new BotSenseContext
        {
            Transform = transform,
            View = controller,
            Settings = controller.Settings,
            Body = GetComponent<Rigidbody2D>(),
            BodyCollider = GetComponent<Collider2D>(),
            Finish = FindAnyObjectByType<FinishLine>(),
            Traps = FindObjectsByType<Trap>(),
            Deaths = DeathMemory.Shared,
            GroundFilter = MakeFilter(groundLayer, false),
            HazardFilter = MakeFilter(hazardLayer, true),
            GroundAndHazardFilter = MakeFilter(groundLayer | hazardLayer, true),
            HazardLayer = hazardLayer
        };

        // a sorrend számít: a célpont adja a nézési irányt, a fejtér pedig a terepmintákra épül
        _instantSensors = new ISensor[] { _goal, _self };
        _worldSensors = new ISensor[] { ground, terrain, _headroom, obstacle, walls, hazard, suspicious };

        // minden bot egy fizikai lépéssel később kezd, hogy ne ugyanabban a lépésben vessenek sugarat
        _phaseOffset = (_spawnCounter++ * Time.fixedDeltaTime) % Interval;
    }

    private void OnEnable()
    {
        if (_health != null) _health.Died += OnDied;
        if (_ctx.Finish != null) _ctx.Finish.RunnerFinished += OnRunnerFinished;

        _nextWorldSenseTime = Time.time + _phaseOffset;
    }

    private void OnDisable()
    {
        if (_health != null) _health.Died -= OnDied;
        if (_ctx.Finish != null) _ctx.Finish.RunnerFinished -= OnRunnerFinished;
    }

    private void FixedUpdate()
    {
        bool alive = _health == null || _health.IsAlive;
        if (!alive || _finished)
        {
            Current.IsSensing = false;
            return;
        }

        Current.IsSensing = true;
        Current.Time = Time.time;

        Run(_instantSensors);

        if (Time.time < _nextWorldSenseTime) return;

        Run(_worldSensors);

        _nextWorldSenseTime += Interval;
        // hosszabb kihagyás (például halál) után nem pótoljuk be a kimaradt köröket
        if (_nextWorldSenseTime < Time.time)
            _nextWorldSenseTime = Time.time + Interval;
    }

    private void Run(ISensor[] sensors)
    {
        for (int i = 0; i < sensors.Length; i++)
            sensors[i].Sense(_ctx, Current);
    }

    private void OnRunnerFinished(RunnerHealth runner)
    {
        if (runner == _health)
            _finished = true;
    }

    // a RunnerHealth ideiglenes R-es újraélesztése után a bot újra a pálya elejéről indul
    private void OnDied(RunnerHealth runner)
    {
        _finished = false;
    }

    private static ContactFilter2D MakeFilter(LayerMask layers, bool includeTriggers)
    {
        return new ContactFilter2D
        {
            useLayerMask = true,
            layerMask = layers,
            useTriggers = includeTriggers
        };
    }

    private void OnDrawGizmosSelected()
    {
        if (!Application.isPlaying || _ctx == null || !Current.IsSensing) return;

        for (int i = 0; i < _instantSensors.Length; i++)
            _instantSensors[i].DrawGizmos(_ctx, Current);

        for (int i = 0; i < _worldSensors.Length; i++)
            _worldSensors[i].DrawGizmos(_ctx, Current);
    }
}
