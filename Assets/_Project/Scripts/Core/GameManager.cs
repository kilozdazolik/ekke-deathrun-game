using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public enum RoundState
{
    Countdown,
    Running,
    RoundOver
}

public enum RoundWinner
{
    None,
    Runners,
    Activator
}

// A kör menete: visszaszámlálás → futás → eredmény → új kör.
// A futók nyernek, ha bármelyikük beér; az activator, ha mind meghaltak.
public class GameManager : MonoBehaviour
{
    [SerializeField] private float countdownSeconds = 3f;
    [SerializeField] private float roundOverSeconds = 4f;
    [SerializeField] private int matchSeed = 12345;
    [SerializeField] private Key restartKey = Key.R;

    public RoundState State { get; private set; }
    public RoundWinner Winner { get; private set; }
    public int Round { get; private set; }
    public int RunnerCount => _runners.Count;
    public int RunnersAlive => CountAlive();
    public float TimeLeft => Mathf.Max(0f, _stateEnd - Time.time);
    public float TimeInState => Time.time - _stateStart;

    public event System.Action<RoundState> StateChanged;

    private readonly List<RunnerHealth> _runners = new List<RunnerHealth>();
    private TrapActivator[] _activators;
    private Trap[] _traps;
    private BotIdentity[] _bots;
    private FinishLine _finish;
    private float _stateStart;
    private float _stateEnd;

    private void Awake()
    {
        _activators = FindObjectsByType<TrapActivator>();
        _traps = FindObjectsByType<Trap>();
        _bots = FindObjectsByType<BotIdentity>();
        _finish = FindAnyObjectByType<FinishLine>();

        // az activator is futó-prefabból készül, de nem versenyez
        foreach (RunnerHealth runner in FindObjectsByType<RunnerHealth>())
        {
            if (runner.GetComponent<TrapActivator>() == null)
                _runners.Add(runner);
        }
    }

    private void OnEnable()
    {
        foreach (RunnerHealth runner in _runners)
            runner.Died += OnRunnerDied;

        if (_finish != null) _finish.RunnerFinished += OnRunnerFinished;
    }

    private void OnDisable()
    {
        foreach (RunnerHealth runner in _runners)
            runner.Died -= OnRunnerDied;

        if (_finish != null) _finish.RunnerFinished -= OnRunnerFinished;
    }

    private void Start()
    {
        StartRound();
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current[restartKey].wasPressedThisFrame)
        {
            StartRound();
            return;
        }

        if (Time.time < _stateEnd) return;

        if (State == RoundState.Countdown)
        {
            SetFrozen(false);
            Enter(RoundState.Running, float.PositiveInfinity);
        }
        else if (State == RoundState.RoundOver)
        {
            StartRound();
        }
    }

    private void StartRound()
    {
        Round++;
        Winner = RoundWinner.None;

        foreach (Trap trap in _traps)
            trap.ResetTrap();

        foreach (RunnerHealth runner in _runners)
            runner.Respawn();

        foreach (BotIdentity bot in _bots)
            bot.Reseed(matchSeed + Round);

        SetFrozen(true);
        Enter(RoundState.Countdown, countdownSeconds);
    }

    private void EndRound(RoundWinner winner)
    {
        Winner = winner;
        SetFrozen(true);
        Enter(RoundState.RoundOver, roundOverSeconds);
    }

    private void OnRunnerDied(RunnerHealth runner)
    {
        DeathMemory.Shared.Report(runner.transform.position);

        if (State == RoundState.Running && CountAlive() == 0)
            EndRound(RoundWinner.Activator);
    }

    private void OnRunnerFinished(RunnerHealth runner)
    {
        if (State == RoundState.Running && _runners.Contains(runner))
            EndRound(RoundWinner.Runners);
    }

    // Visszaszámlálás alatt és a kör végén senki nem mozoghat és nem süthet el csapdát.
    private void SetFrozen(bool frozen)
    {
        foreach (RunnerHealth runner in _runners)
        {
            if (runner.IsAlive)
                runner.GetComponent<RunnerController>().enabled = !frozen;
        }

        foreach (TrapActivator activator in _activators)
        {
            activator.enabled = !frozen;

            RunnerController body = activator.GetComponent<RunnerController>();
            if (body != null) body.enabled = !frozen;
        }
    }

    private void Enter(RoundState state, float duration)
    {
        State = state;
        _stateStart = Time.time;
        _stateEnd = Time.time + duration;
        StateChanged?.Invoke(state);
    }

    private int CountAlive()
    {
        int alive = 0;
        foreach (RunnerHealth runner in _runners)
        {
            if (runner.IsAlive) alive++;
        }

        return alive;
    }
}
