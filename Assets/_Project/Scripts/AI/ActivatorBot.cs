using System.Collections.Generic;
using UnityEngine;

// Test nélküli "rendező": a folyosón sétálva a gombokhoz megy, és elsüti a csapdát,
// amikor egy futó odaér. A séta és a reakcióidő miatt nem tökéletes.
public class ActivatorBot : MonoBehaviour
{
    [SerializeField] private float walkSpeed = 6f;
    [SerializeField] private float buttonReach = 1.5f;
    // ennyivel a csapda előtt lévő futóra süti el
    [SerializeField] private float triggerDistance = 2f;
    [SerializeField] private Vector2 reactionDelay = new Vector2(0.15f, 0.35f);

    private readonly BotRandom _random = new BotRandom(0);
    private IReadOnlyList<RunnerHealth> _runners = System.Array.Empty<RunnerHealth>();
    private Trap[] _traps;
    private FinishLine _finish;
    private float _x;
    private Trap _pending;
    private float _fireAt;

    private void Awake()
    {
        _traps = FindObjectsByType<Trap>();
        _finish = FindAnyObjectByType<FinishLine>();
    }

    public void BeginRound(IReadOnlyList<RunnerHealth> runners, int seed)
    {
        _runners = runners;
        _random.Reseed(seed);
        _pending = null;
        _x = StartX();
    }

    private void Update()
    {
        Trap goal = NextTrapAhead();
        if (goal != null)
            _x = Mathf.MoveTowards(_x, goal.ButtonPosition.x, walkSpeed * Time.deltaTime);

        if (_pending != null)
        {
            if (Time.time < _fireAt) return;

            if (_pending.CanActivate && InReach(_pending))
                _pending.Activate();

            _pending = null;
            return;
        }

        foreach (Trap trap in _traps)
        {
            if (!trap.CanActivate || !InReach(trap) || !RunnerApproaching(trap)) continue;

            _pending = trap;
            _fireAt = Time.time + _random.Range(reactionDelay.x, reactionDelay.y);
            return;
        }
    }

    private bool InReach(Trap trap)
    {
        return Mathf.Abs(trap.ButtonPosition.x - _x) <= buttonReach;
    }

    private bool RunnerApproaching(Trap trap)
    {
        foreach (RunnerHealth runner in _runners)
        {
            if (!runner.IsAlive) continue;

            float ahead = (trap.transform.position.x - runner.transform.position.x) * Direction(runner);
            if (ahead >= 0f && ahead <= triggerDistance) return true;
        }

        return false;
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

            float ahead = (trap.transform.position.x - leader.transform.position.x) * Direction(leader);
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
