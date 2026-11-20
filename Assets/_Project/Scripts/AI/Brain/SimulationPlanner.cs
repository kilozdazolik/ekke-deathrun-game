using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

// A manővereket előre lejátssza a bot által látott világban, és best-first kereséssel láncolja őket
// (például "ugrás + levegőugrás a falra, falugrás, vissza a falra"). Mindig csak az első manővert hajtja végre,
// utána a következő döntési pontnál újratervez. A várakozó és óvatos szabályok a RuleBasedPlannerből jönnek.
[System.Serializable]
public class SimulationPlanner : IBotPlanner
{
    [SerializeField] private int maxSimulations = 120;
    [SerializeField] private float replanInterval = 0.15f;
    // a célig hátralévő távolságban a magasságkülönbség ennyiszer számít: a cél gyakran fent van
    [SerializeField] private float heightWeight = 2f;
    // ugrásonkénti plusz költség másodpercben, hogy ok nélkül ne ugráljon
    [SerializeField] private float jumpCost = 0.1f;
    // pluszköltség, ha a landolás a peremhez vagy veszélyhez közelebb van a biztonsági ráhagyásnál
    [SerializeField] private float edgePenalty = 0.5f;
    // a biztonsági ráhagyás: x = a legóvatosabb, y = a legvakmerőbb botnál
    [SerializeField] private Vector2 landingMargin = new Vector2(0.35f, 0.05f);
    // Ha a keret alatt nem ért célba, a haladás többet számít az eltelt időnél: különben az olcsó,
    // de zsákutcás lépést választaná (például nekifut a falnak, ahelyett hogy felugrana rá).
    [SerializeField] private float partialTimeWeight = 0.5f;

    private const float DedupCellSize = 0.25f;
    // a gyors úthoz a sima futásnak legalább ennyire kell haladnia és ennyire egy szinten maradnia
    private const float CruiseMinProgress = 0.9f;
    private const float CruiseMaxDrop = 0.05f;

    private struct Node
    {
        public Vector2 Position;
        public RunnerMotorState Motor;
        public float G;
        public float H;
        public int Parent;
        public Maneuver Maneuver;
        public Maneuver First;

        public float F => G + H;
    }

    private readonly BotWorldView _world = new BotWorldView();
    private readonly List<Node> _nodes = new List<Node>();
    private readonly List<int> _open = new List<int>();
    private readonly HashSet<long> _visited = new HashSet<long>();
    private readonly List<int> _chain = new List<int>();
    private readonly Stopwatch _stopwatch = new Stopwatch();

    private RuleBasedPlanner _rules;
    private RunnerSimulator _simulator;
    private RunnerShape _shape;
    private BotProfile _profile;
    private MovementSettings _settings;
    private float _nextPlanTime;
    private ManeuverContext _lastContext;

    // hibakereséshez: a legutóbb választott út és a tervezés ideje
    public List<Vector2> LastPath { get; } = new List<Vector2>();
    public string LastPlan { get; private set; } = "";
    public float LastPlanMilliseconds { get; private set; }
    // ahova a választott első manőver végén a szimuláció szerint érkezik
    public Vector2 PredictedEnd { get; private set; }

    public void Configure(RuleBasedPlanner rules, RunnerShape shape)
    {
        _rules = rules;
        _shape = shape;
        _simulator = new RunnerSimulator(_world);
    }

    public void Begin(BotProfile profile, BotRandom random)
    {
        _profile = profile;
        _rules.Begin(profile, random);
        _nextPlanTime = 0f;
        LastPath.Clear();
    }

    public BotDecision Plan(BotPerception p, MovementSettings settings, float gravity)
    {
        if (p.Map == null || !p.Target.HasTarget) return _rules.Plan(p, settings, gravity);

        ManeuverContext context = ContextOf(p.Self.Motor);
        bool contextChanged = context != _lastContext;
        _lastContext = context;

        if (!contextChanged && Time.time < _nextPlanTime) return BotDecision.None;
        _nextPlanTime = Time.time + replanInterval;

        if (_rules.TryCaution(p, out BotDecision caution)) return caution;

        _settings = settings;
        _world.Set(p);
        _simulator.Configure(settings, _shape, gravity, Time.fixedDeltaTime);

        _stopwatch.Restart();
        if (context == ManeuverContext.Ground && IsCruiseSafe(p))
        {
            _stopwatch.Stop();
            LastPlanMilliseconds = (float)_stopwatch.Elapsed.TotalMilliseconds;
            LastPlan = "szabad út";
            return BotDecision.None;
        }

        Maneuver best = Search(p);
        _stopwatch.Stop();
        LastPlanMilliseconds = (float)_stopwatch.Elapsed.TotalMilliseconds;

        if (best == null)
        {
            LastPlan = "nincs út";
            return context == ManeuverContext.Ground ? _rules.Plan(p, settings, gravity) : BotDecision.None;
        }

        return best.IsPlainRun ? BotDecision.None : new BotDecision(best);
    }

    private Maneuver Search(BotPerception p)
    {
        _nodes.Clear();
        _open.Clear();
        _visited.Clear();

        Rect finish = p.Target.Area;
        Vector2 goal = finish.center;

        _nodes.Add(new Node
        {
            Position = p.Self.Position,
            Motor = p.Self.Motor,
            H = Heuristic(p.Self.Position, goal),
            Parent = -1
        });
        _open.Add(0);

        int simulations = 0;
        int finished = -1;

        while (_open.Count > 0 && simulations < maxSimulations && finished < 0)
        {
            int index = PopBest();
            Node node = _nodes[index];

            int direction = goal.x >= node.Position.x ? 1 : -1;
            Maneuver[] options = ManeuverLibrary.For(ContextOf(node.Motor), direction, node.Motor.WallSide,
                node.Motor.AirJumpsLeft > 0);

            foreach (Maneuver maneuver in options)
            {
                if (simulations++ >= maxSimulations) break;

                SimResult result = _simulator.Run(node.Position, node.Motor, maneuver, finish);
                if (result.Outcome == SimOutcome.Died || result.Outcome == SimOutcome.Timeout) continue;

                Node child = new Node
                {
                    Position = result.Position,
                    Motor = result.Motor,
                    G = node.G + result.Time + (maneuver.HasJump ? jumpCost : 0f) + LandingPenalty(result),
                    H = result.Outcome == SimOutcome.Finished ? 0f : Heuristic(result.Position, goal),
                    Parent = index,
                    Maneuver = maneuver,
                    First = node.Parent < 0 ? maneuver : node.First
                };

                if (result.Outcome == SimOutcome.Finished)
                {
                    _nodes.Add(child);
                    finished = _nodes.Count - 1;
                    break;
                }

                if (!_visited.Add(KeyOf(result))) continue;

                _nodes.Add(child);
                _open.Add(_nodes.Count - 1);
            }
        }

        int chosen = finished >= 0 ? finished : BestPartial();
        Describe(chosen, finished >= 0, simulations, finish);
        return chosen > 0 ? _nodes[chosen].First : null;
    }

    // Ha a következő fél másodpercnyi futás sík, akadály és perem nélküli, és a cél még nincs a közelben,
    // nem kell keresni: most úgysem érdemes ugrani. A kereséssel ez a tervezési idő nagy részét megspórolja.
    private bool IsCruiseSafe(BotPerception p)
    {
        int direction = p.Target.Direction;
        Maneuver cruise = ManeuverLibrary.Cruise(direction);
        SimResult result = _simulator.Run(p.Self.Position, p.Self.Motor, cruise, p.Target.Area);

        if (result.Outcome != SimOutcome.Landed) return false;
        if (p.Self.Position.y - result.Position.y > CruiseMaxDrop) return false;

        float expected = _settings.MoveSpeed * cruise.MinDuration * CruiseMinProgress;
        float progress = (result.Position.x - p.Self.Position.x) * direction;
        if (progress < expected) return false;

        float remaining = Mathf.Abs(p.Target.Area.center.x - result.Position.x);
        return remaining > progress && LandingPenalty(result) == 0f;
    }

    private int PopBest()
    {
        int bestSlot = 0;
        for (int i = 1; i < _open.Count; i++)
        {
            if (_nodes[_open[i]].F < _nodes[_open[bestSlot]].F) bestSlot = i;
        }

        int index = _open[bestSlot];
        _open[bestSlot] = _open[_open.Count - 1];
        _open.RemoveAt(_open.Count - 1);
        return index;
    }

    private int BestPartial()
    {
        int best = -1;
        float bestScore = float.MaxValue;

        for (int i = 1; i < _nodes.Count; i++)
        {
            float score = _nodes[i].H + partialTimeWeight * _nodes[i].G;
            if (score < bestScore)
            {
                bestScore = score;
                best = i;
            }
        }

        return best;
    }

    private float Heuristic(Vector2 position, Vector2 goal)
    {
        float dx = goal.x - position.x;
        float dy = (goal.y - position.y) * heightWeight;
        return Mathf.Sqrt(dx * dx + dy * dy) / _settings.MoveSpeed;
    }

    // a talp két oldalán a ráhagyásnyi távolságban is talajnak kell lennie, és nem lehet ott veszély
    private float LandingPenalty(SimResult result)
    {
        if (result.Outcome != SimOutcome.Landed) return 0f;

        float courage = _profile != null ? _profile.Courage : 0.5f;
        float margin = Mathf.Lerp(landingMargin.x, landingMargin.y, courage);

        float feetY = result.Position.y - _settings.StandHeight * 0.5f;
        Rect left = new Rect(result.Position.x - margin - 0.05f, feetY - 0.1f, 0.1f, 0.1f);
        Rect right = new Rect(result.Position.x + margin - 0.05f, feetY - 0.1f, 0.1f, 0.1f);
        Rect around = new Rect(result.Position.x - _shape.Width * 0.5f - margin, feetY,
            _shape.Width + 2f * margin, _settings.StandHeight);

        bool safe = _world.OverlapsSolid(left) && _world.OverlapsSolid(right) && !_world.OverlapsDeadly(around);
        return safe ? 0f : edgePenalty;
    }

    private static ManeuverContext ContextOf(RunnerMotorState motor)
    {
        if (motor.IsOnWall) return ManeuverContext.Wall;
        return motor.IsGrounded ? ManeuverContext.Ground : ManeuverContext.Air;
    }

    private static long KeyOf(SimResult result)
    {
        long x = Mathf.RoundToInt(result.Position.x / DedupCellSize) + 100000;
        long y = Mathf.RoundToInt(result.Position.y / DedupCellSize) + 100000;
        long context = (long)ContextOf(result.Motor);
        long airJumps = Mathf.Clamp(result.Motor.AirJumpsLeft, 0, 3);
        return ((x * 200000 + y) * 4 + context) * 4 + airJumps;
    }

    // a választott út újraszimulálva, hogy a gizmo kirajzolhassa
    private void Describe(int chosen, bool reachesFinish, int simulations, Rect finish)
    {
        LastPath.Clear();
        _chain.Clear();
        for (int i = chosen; i > 0; i = _nodes[i].Parent)
            _chain.Add(i);

        var names = new System.Text.StringBuilder();
        for (int c = _chain.Count - 1; c >= 0; c--)
        {
            Node node = _nodes[_chain[c]];
            Node parent = _nodes[node.Parent];
            SimResult result = _simulator.Run(parent.Position, parent.Motor, node.Maneuver, finish, LastPath);
            if (c == _chain.Count - 1) PredictedEnd = result.Position;

            if (names.Length > 0) names.Append(" > ");
            names.Append(node.Maneuver.Name);
        }

        if (reachesFinish) names.Append(" > CÉL");
        names.Append(" (").Append(simulations).Append(')');
        LastPlan = names.ToString();
    }
}
