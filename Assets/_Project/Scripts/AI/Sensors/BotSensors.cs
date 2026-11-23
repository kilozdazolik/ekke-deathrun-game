using System.Collections.Generic;
using UnityEngine;

namespace Deathrun
{
    // Lefuttatja a szenzorokat, és kitölti a pillanatképet. Csak észlel, döntést nem hoz.
    [RequireComponent(typeof(BotIdentity))]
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
        [SerializeField] private BoxSensor boxes = new BoxSensor();

        // a friss mérés; a bot ezt nem látja, csak a késleltetett Perceived-et
        public BotPerception Current { get; } = new BotPerception();
        public BotPerception Perceived { get; } = new BotPerception();
        public float ReactionDelay { get; private set; }

        private readonly PerceptionDelay _delay = new PerceptionDelay();
        private readonly GoalSensor _goal = new GoalSensor();
        private readonly SelfSensor _self = new SelfSensor();
        private readonly HeadroomSensor _headroom = new HeadroomSensor();

        private ISensor[] _instantSensors;
        private ISensor[] _worldSensors;

        private BotSenseContext _ctx;
        private BotIdentity _identity;
        private RunnerHealth _health;
        private float _phaseOffset;
        private float _nextWorldSenseTime;
        private bool _finished;

        private float Interval => 1f / Mathf.Max(updateRateHz, 1f);

        private void Reset()
        {
            groundLayer = LayerMask.GetMask("Ground");
            hazardLayer = LayerMask.GetMask("Hazard");
        }

        private void Awake()
        {
            RunnerController controller = GetComponent<RunnerController>();
            _health = GetComponent<RunnerHealth>();
            _identity = GetComponent<BotIdentity>();

            _ctx = new BotSenseContext
            {
                Transform = transform,
                View = controller,
                Controller = controller,
                Settings = controller.Settings,
                Body = GetComponent<Rigidbody2D>(),
                BodyCollider = GetComponent<Collider2D>(),
                Finish = FindAnyObjectByType<FinishLine>(),
                Traps = FindObjectsByType<Trap>(),
                Deaths = DeathMemory.Shared,
                GroundFilter = MakeFilter(groundLayer, false),
                HazardFilter = MakeFilter(hazardLayer, true),
                GroundAndHazardFilter = MakeFilter(groundLayer | hazardLayer, true),
                GroundLayer = groundLayer,
                HazardLayer = hazardLayer
            };
            CollectTrapColliders(_ctx);
            _ctx.FinishArea = AreaOf(_ctx.Finish);

            // a sorrend számít: a célpont adja a nézési irányt, a fejtér pedig a terepmintákra épül
            _instantSensors = new ISensor[] { _goal, _self };
            _worldSensors = new ISensor[] { ground, terrain, _headroom, obstacle, walls, hazard, suspicious, boxes };

            // minden bot egy fizikai lépéssel később kezd, hogy ne ugyanabban a lépésben vessenek sugarat
            _phaseOffset = (_identity.Index * Time.fixedDeltaTime) % Interval;
        }

        private void Start()
        {
            BeginLife();
        }

        private void OnEnable()
        {
            if (_health != null) _health.Respawned += OnRespawned;
            if (_ctx.Finish != null) _ctx.Finish.RunnerFinished += OnRunnerFinished;

            _nextWorldSenseTime = Time.time + _phaseOffset;
        }

        private void OnDisable()
        {
            if (_health != null) _health.Respawned -= OnRespawned;
            if (_ctx.Finish != null) _ctx.Finish.RunnerFinished -= OnRunnerFinished;
        }

        private void FixedUpdate()
        {
            bool alive = _health == null || _health.IsAlive;
            if (!alive || _finished)
            {
                Current.IsSensing = false;
                Perceived.IsSensing = false;
                return;
            }

            Current.IsSensing = true;
            Current.Time = Time.time;

            Run(_instantSensors);

            if (Time.time >= _nextWorldSenseTime)
            {
                Run(_worldSensors);
                _delay.Push(Current, MeasurementScale());

                _nextWorldSenseTime += Interval;
                // hosszabb kihagyás (például halál) után nem pótoljuk be a kimaradt köröket
                if (_nextWorldSenseTime < Time.time)
                    _nextWorldSenseTime = Time.time + Interval;
            }

            _delay.Compose(Current, ReactionDelay, Perceived);
        }

        // Újraéledéskor a profilból sorsol; a GameManager előtte már újramagozta a véletlent.
        private void BeginLife()
        {
            BotProfile profile = _identity.Profile;
            ReactionDelay = _identity.Random.Range(profile.ReactionTime.x, profile.ReactionTime.y);
            _ctx.SightMultiplier = profile.SightMultiplier;
            _delay.Clear();

            if (_ctx.KnownTraps == null || _ctx.KnownTraps.Length != _ctx.Traps.Length)
                _ctx.KnownTraps = new bool[_ctx.Traps.Length];

            for (int i = 0; i < _ctx.KnownTraps.Length; i++)
                _ctx.KnownTraps[i] = _identity.Random.Chance(profile.MapKnowledge);
        }

        private float MeasurementScale()
        {
            float noise = _identity.Profile.MeasurementNoise;
            return 1f + _identity.Random.Range(-noise, noise);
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

        private void OnRespawned(RunnerHealth runner)
        {
            _finished = false;
            BeginLife();
        }

        private static Rect AreaOf(FinishLine finish)
        {
            if (finish == null) return default;

            Collider2D area = finish.GetComponent<Collider2D>();
            if (area == null) return new Rect(finish.transform.position, Vector2.zero);

            return new Rect(area.bounds.min, area.bounds.size);
        }

        private static void CollectTrapColliders(BotSenseContext ctx)
        {
            var colliders = new List<Collider2D>();
            var owners = new List<Trap>();

            foreach (Trap trap in ctx.Traps)
            {
                foreach (Collider2D c in trap.GetComponentsInChildren<Collider2D>(true))
                {
                    colliders.Add(c);
                    owners.Add(trap);
                }
            }

            ctx.TrapColliders = colliders.ToArray();
            ctx.TrapColliderOwners = owners.ToArray();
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
}
