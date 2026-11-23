using System.Collections.Generic;
using UnityEngine;

namespace Deathrun
{
    // A futó szerepnél ez irányítja az activator karaktert: a folyosón a gombokhoz fut, és megbecsüli,
    // mikor ér egy futó a csapdához. Hogy mennyire jól, azt a profilja adja: reakcióidő, időzítési hiba,
    // előrelátás, türelem, tanulás és blöff. Karakter nélkül test nélküli "rendezőként" játszik.
    public class ActivatorBot : MonoBehaviour, IRunnerInput
    {
        [SerializeField] private float buttonReach = 1.5f;
        // körönként ezek közül sorsol; ha üres, az alapprofil játszik
        [SerializeField] private ActivatorProfile[] profiles;

        // a csapda közepén kicsit túljutott futó is még elkapható
        private const float AheadSlack = 0.5f;
        // ennél lassabb futónál nem becsül érkezést (például vár a csapda előtt)
        private const float MinApproachSpeed = 0.5f;
        // a türelmes activator az első futó után legfeljebb ennyivel később érkezőket várja ki
        private const float GroupWindow = 0.8f;
        // ennyire közel már a gombnál áll
        private const float ArriveDistance = 0.15f;
        // a tanult időzítési korrekció legfeljebb ennyi másodperc
        private const float MaxBias = 0.6f;
        // ennél nagyobb tévedésből nem tanul (például a futó megállt a csapda előtt)
        private const float MaxLearnError = 1.5f;
        // a blöffnél ennyit fut el a gombtól, és legalább ennyi ideig marad távol
        private const float FeintDistance = 2.5f;
        private const float FeintHold = 0.4f;

        private readonly BotRandom _random = new BotRandom(0);
        // csapdánként: ennyivel korábban süti el, mint amit a profilja diktálna
        private readonly Dictionary<Trap, float> _bias = new Dictionary<Trap, float>();
        private IReadOnlyList<RunnerHealth> _runners = System.Array.Empty<RunnerHealth>();
        private Rigidbody2D[] _bodies = System.Array.Empty<Rigidbody2D>();
        private Trap[] _traps;
        private FinishLine _finish;
        private ActivatorProfile _profile;
        private TrapActivator _body;
        private RunnerController _bodyController;
        // test nélküli játéknál a bot helye a folyosón
        private float _x;

        private Trap _pending;
        private int _pendingRunner;
        private float _fireAt;
        // a következő elsütéshez előre sorsolt reakcióidő és türelem
        private float _reaction;
        private bool _patient;

        private Trap _bluffRolledFor;
        private bool _willBluff;
        private bool _feinting;
        private float _feintStart;

        private Trap _shotTrap;
        private int _shotRunner;
        private float _shotStrikeAt;

        public ActivatorProfile Profile => _profile;
        public float Move { get; private set; }
        public bool JumpPressed => false;
        public bool SlideHeld => false;

        private float X => _body != null ? _body.transform.position.x : _x;

        private void Awake()
        {
            _traps = FindObjectsByType<Trap>();
            _finish = FindAnyObjectByType<FinishLine>();
        }

        // A futó szerepnél a bot irányítja az activator karaktert, az activator szerepnél a játékos.
        public void TakeControl(TrapActivator body)
        {
            SetPlayerControl(body, false);
            _body = body;
            _bodyController = body.GetComponent<RunnerController>();
            _bodyController.SetInput(this);
        }

        public void ReleaseControl(TrapActivator body)
        {
            SetPlayerControl(body, true);
            body.GetComponent<RunnerController>().SetInput(body.GetComponent<PlayerRunnerInput>());
            if (_body == body) _body = null;
            Move = 0f;
        }

        private static void SetPlayerControl(TrapActivator body, bool on)
        {
            body.GetComponent<PlayerRunnerInput>().enabled = on;
            body.GetComponent<PlayerActivatorInput>().enabled = on;
        }

        public void BeginRound(IReadOnlyList<RunnerHealth> runners, int seed, bool newMatch)
        {
            _runners = runners;
            _bodies = new Rigidbody2D[runners.Count];
            for (int i = 0; i < runners.Count; i++)
                _bodies[i] = runners[i].GetComponent<Rigidbody2D>();

            _random.Reseed(seed);
            _profile = profiles != null && profiles.Length > 0
                ? profiles[Mathf.Min((int)(_random.Value * profiles.Length), profiles.Length - 1)]
                : ActivatorProfile.Default;

            // a tanultakat a meccs végéig megtartja, a következő meccsen elölről kezdi
            if (newMatch) _bias.Clear();

            _pending = null;
            _shotTrap = null;
            _bluffRolledFor = null;
            _feinting = false;
            _x = StartX();
            Move = 0f;
            RollNextPress();
        }

        private void Update()
        {
            LearnFromLastShot();

            Trap goal = NextTrapAhead();
            Walk(goal != null ? FeintTarget(goal) : X);

            if (_pending != null)
            {
                if (Time.time < _fireAt) return;

                if (_pending.CanActivate && InReach(_pending))
                    Shoot(_pending, _pendingRunner);

                _pending = null;
                RollNextPress();
                return;
            }

            foreach (Trap trap in _traps)
            {
                if (!trap.CanActivate || !InReach(trap) || !TryEstimateArrival(trap, out float arrival, out int runner)) continue;

                // Akkor dönt, amikor a futó érkezéséig már csak a reakcióidő és a csapda indulása van hátra;
                // az előrelátás ebből annyit vesz figyelembe, amennyire jól becsül.
                if (arrival > Lead(trap)) continue;

                _pending = trap;
                _pendingRunner = runner;
                _fireAt = Time.time + _reaction + _random.Range(-_profile.TimingError, _profile.TimingError);
                return;
            }
        }

        private float Lead(Trap trap) => _profile.Anticipation * (_reaction + trap.StrikeDelay) + Bias(trap);

        private float Bias(Trap trap) => _bias.TryGetValue(trap, out float bias) ? bias : 0f;

        private void Walk(float target)
        {
            if (_body == null)
            {
                _x = Mathf.MoveTowards(_x, target, _profile.WalkSpeed * Time.deltaTime);
                return;
            }

            float delta = target - X;
            float max = Mathf.Clamp01(_profile.WalkSpeed / _bodyController.Settings.MoveSpeed);
            // a gomb előtt lelassít, hogy ne fusson túl rajta
            Move = Mathf.Abs(delta) < ArriveDistance ? 0f : Mathf.Clamp(delta * 2f, -max, max);
        }

        // Blöff: amikor egy futó közeledik, a bot elfut a következő gomb felé, mintha ezt a csapdát kihagyná,
        // aztán időben visszafut és elsüti. Csapdánként egyszer, a profil szerinti eséllyel.
        private float FeintTarget(Trap goal)
        {
            float button = goal.ButtonPosition.x;
            if (_bluffRolledFor != goal)
            {
                _bluffRolledFor = goal;
                _willBluff = _body != null && _random.Chance(_profile.Bluff);
                _feinting = false;
            }

            if (!_willBluff || _pending != null) return button;
            if (!_feinting && !InReach(goal)) return button;
            if (!TryEstimateArrival(goal, out float arrival, out _)) return button;

            float back = FeintDistance / Mathf.Max(_profile.WalkSpeed, 0.1f) + 0.1f;
            bool enoughTime = arrival - Lead(goal) > back;
            bool heldLongEnough = _feinting && Time.time - _feintStart >= FeintHold;

            if (!_feinting && arrival - Lead(goal) > back + FeintHold)
            {
                _feinting = true;
                _feintStart = Time.time;
            }
            else if (_feinting && (!enoughTime || heldLongEnough && arrival - Lead(goal) <= back + 0.2f))
            {
                _feinting = false;
                _willBluff = false;
            }

            return _feinting ? button + RunDirection(button) * FeintDistance : button;
        }

        private void Shoot(Trap trap, int runner)
        {
            trap.Activate();
            _shotTrap = trap;
            _shotRunner = runner;
            _shotStrikeAt = Time.time + trap.StrikeDelay;
        }

        // A csapda lecsapásakor megnézi, hol tart a célzott futó: ha már túljutott, legközelebb korábban
        // süti el, ha még oda sem ért, később. Ha meghalt vagy a zónában van, jó volt az időzítés.
        private void LearnFromLastShot()
        {
            if (_shotTrap == null || Time.time < _shotStrikeAt) return;

            Trap trap = _shotTrap;
            _shotTrap = null;
            if (_shotRunner >= _runners.Count || !_runners[_shotRunner].IsAlive || _bodies[_shotRunner] == null) return;

            RunnerHealth runner = _runners[_shotRunner];
            float x = runner.transform.position.x;
            if (x >= trap.StrikeXMin && x <= trap.StrikeXMax) return;

            int direction = Direction(runner);
            float speed = _bodies[_shotRunner].linearVelocity.x * direction;
            if (speed < MinApproachSpeed) return;

            float late = (x - trap.StrikeX) * direction / speed;
            if (Mathf.Abs(late) > MaxLearnError) return;

            _bias[trap] = Mathf.Clamp(Bias(trap) + _profile.Learning * late, -MaxBias, MaxBias);
        }

        private void RollNextPress()
        {
            _reaction = _random.Range(_profile.ReactionTime.x, _profile.ReactionTime.y);
            _patient = _random.Chance(_profile.Patience);
        }

        private bool InReach(Trap trap)
        {
            return Mathf.Abs(trap.ButtonPosition.x - X) <= buttonReach;
        }

        // Hány másodperc múlva ér a csapdához a célzott futó. A türelmes activator a közvetlenül
        // mögötte jövőket is kivárja, és a csoport közepére céloz, hogy az elsők se jussanak át.
        private bool TryEstimateArrival(Trap trap, out float arrival, out int target)
        {
            float first = float.MaxValue;
            target = -1;
            for (int i = 0; i < _runners.Count; i++)
            {
                if (TryArrivalOf(i, trap, out float t) && t < first)
                {
                    first = t;
                    target = i;
                }
            }

            arrival = first;
            if (target < 0) return false;
            if (!_patient) return true;

            float last = first;
            for (int i = 0; i < _runners.Count; i++)
            {
                if (TryArrivalOf(i, trap, out float t) && t <= first + GroupWindow) last = Mathf.Max(last, t);
            }

            arrival = (first + last) * 0.5f;
            return true;
        }

        private bool TryArrivalOf(int index, Trap trap, out float arrival)
        {
            arrival = 0f;
            RunnerHealth runner = _runners[index];
            if (!runner.IsAlive || _bodies[index] == null) return false;

            int direction = Direction(runner);
            float ahead = (trap.StrikeX - runner.transform.position.x) * direction;
            float speed = _bodies[index].linearVelocity.x * direction;
            if (ahead < -AheadSlack || speed < MinApproachSpeed) return false;

            arrival = Mathf.Max(ahead, 0f) / speed;
            return true;
        }

        // a vezető futó előtti legközelebbi, még elsüthető csapda gombjához megy
        private Trap NextTrapAhead()
        {
            RunnerHealth leader = Leader();
            if (leader == null) return null;

            Trap best = null;
            float bestAhead = float.MaxValue;

            foreach (Trap trap in _traps)
            {
                if (!trap.CanActivate) continue;

                float ahead = (trap.StrikeX - leader.transform.position.x) * Direction(leader);
                if (ahead < 0f || ahead >= bestAhead) continue;

                best = trap;
                bestAhead = ahead;
            }

            return best;
        }

        private RunnerHealth Leader()
        {
            RunnerHealth leader = null;
            float best = float.MaxValue;

            // for, nem foreach: az IReadOnlyList felsorolója minden hívásnál szemetet hagyna
            for (int i = 0; i < _runners.Count; i++)
            {
                RunnerHealth runner = _runners[i];
                if (!runner.IsAlive) continue;

                float remaining = _finish != null
                    ? Mathf.Abs(_finish.transform.position.x - runner.transform.position.x)
                    : -runner.transform.position.x;

                if (remaining < best)
                {
                    best = remaining;
                    leader = runner;
                }
            }

            return leader;
        }

        private int Direction(RunnerHealth runner) => RunDirection(runner.transform.position.x);

        // merre van a cél ettől a ponttól
        private int RunDirection(float x)
        {
            if (_finish == null) return 1;
            return _finish.transform.position.x >= x ? 1 : -1;
        }

        private float StartX()
        {
            float x = float.MaxValue;
            foreach (Trap trap in _traps)
                x = Mathf.Min(x, trap.ButtonPosition.x);

            return _traps.Length > 0 ? x : 0f;
        }

        private void OnDrawGizmos()
        {
            if (!Application.isPlaying || !enabled) return;

            Gizmos.color = Color.cyan;
            float y = _traps.Length > 0 ? _traps[0].ButtonPosition.y : 0f;
            Gizmos.DrawWireSphere(new Vector3(X, y), buttonReach);
        }
    }
}
