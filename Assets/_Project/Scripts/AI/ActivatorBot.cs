using System.Collections.Generic;
using UnityEngine;

namespace Deathrun
{
    // Test nélküli "rendező": a folyosón sétálva a gombokhoz megy, és megbecsüli, mikor ér egy futó a csapdához.
    // Hogy mennyire jól, azt a profilja adja: reakcióidő, időzítési hiba, előrelátás, türelem.
    public class ActivatorBot : MonoBehaviour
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

        private readonly BotRandom _random = new BotRandom(0);
        private IReadOnlyList<RunnerHealth> _runners = System.Array.Empty<RunnerHealth>();
        private Rigidbody2D[] _bodies = System.Array.Empty<Rigidbody2D>();
        private Trap[] _traps;
        private FinishLine _finish;
        private ActivatorProfile _profile;
        private float _x;
        private Trap _pending;
        private float _fireAt;
        // a következő elsütéshez előre sorsolt reakcióidő és türelem
        private float _reaction;
        private bool _patient;

        public ActivatorProfile Profile => _profile;

        private void Awake()
        {
            _traps = FindObjectsByType<Trap>();
            _finish = FindAnyObjectByType<FinishLine>();
        }

        public void BeginRound(IReadOnlyList<RunnerHealth> runners, int seed)
        {
            _runners = runners;
            _bodies = new Rigidbody2D[runners.Count];
            for (int i = 0; i < runners.Count; i++)
                _bodies[i] = runners[i].GetComponent<Rigidbody2D>();

            _random.Reseed(seed);
            _profile = profiles != null && profiles.Length > 0
                ? profiles[Mathf.Min((int)(_random.Value * profiles.Length), profiles.Length - 1)]
                : ActivatorProfile.Default;

            _pending = null;
            _x = StartX();
            RollNextPress();
        }

        private void Update()
        {
            Trap goal = NextTrapAhead();
            if (goal != null)
                _x = Mathf.MoveTowards(_x, goal.ButtonPosition.x, _profile.WalkSpeed * Time.deltaTime);

            if (_pending != null)
            {
                if (Time.time < _fireAt) return;

                if (_pending.CanActivate && InReach(_pending))
                    _pending.Activate();

                _pending = null;
                RollNextPress();
                return;
            }

            foreach (Trap trap in _traps)
            {
                if (!trap.CanActivate || !InReach(trap) || !TryEstimateArrival(trap, out float arrival)) continue;

                // Akkor dönt, amikor a futó érkezéséig már csak a reakcióidő és a csapda indulása van hátra;
                // az előrelátás ebből annyit vesz figyelembe, amennyire jól becsül.
                float lead = _profile.Anticipation * (_reaction + trap.StrikeDelay);
                if (arrival > lead) continue;

                _pending = trap;
                _fireAt = Time.time + _reaction + _random.Range(-_profile.TimingError, _profile.TimingError);
                return;
            }
        }

        private void RollNextPress()
        {
            _reaction = _random.Range(_profile.ReactionTime.x, _profile.ReactionTime.y);
            _patient = _random.Chance(_profile.Patience);
        }

        private bool InReach(Trap trap)
        {
            return Mathf.Abs(trap.ButtonPosition.x - _x) <= buttonReach;
        }

        // Hány másodperc múlva ér a csapdához a célzott futó. A türelmes activator a közvetlenül
        // mögötte jövőket is kivárja, és a csoport közepére céloz, hogy az elsők se jussanak át.
        private bool TryEstimateArrival(Trap trap, out float arrival)
        {
            float first = float.MaxValue;
            for (int i = 0; i < _runners.Count; i++)
            {
                if (TryArrivalOf(i, trap, out float t)) first = Mathf.Min(first, t);
            }

            arrival = first;
            if (first == float.MaxValue) return false;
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

            foreach (RunnerHealth runner in _runners)
            {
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

        private int Direction(RunnerHealth runner)
        {
            if (_finish == null) return 1;
            return _finish.transform.position.x >= runner.transform.position.x ? 1 : -1;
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
            Gizmos.DrawWireSphere(new Vector3(_x, y), buttonReach);
        }
    }
}
