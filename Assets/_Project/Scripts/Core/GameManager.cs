using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Deathrun
{
    public enum RoundState
    {
        RoleSelect,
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

    public enum PlayerRole
    {
        Runner,
        Activator
    }

    // Szerepválasztás után a kör menete: visszaszámlálás → futás → eredmény → új kör.
    // A futók nyernek, ha bármelyikük beér; az activator, ha mind meghaltak.
    public class GameManager : MonoBehaviour
    {
        [Header("Round")]
        [SerializeField] private float countdownSeconds = 3f;
        [SerializeField] private float roundOverSeconds = 4f;
        [SerializeField] private int matchSeed = 12345;

        [Header("Colors")]
        [SerializeField] private float colorSaturation = 0.65f;
        [SerializeField] private float colorBrightness = 0.95f;

        [Header("Bots")]
        // meccsenként keverve kapják a botok; üresen mindegyik a saját vagy az alapprofilját használja
        [SerializeField] private BotProfile[] botProfiles;

        [Header("Roles")]
        [SerializeField] private RunnerHealth playerRunner;
        [SerializeField] private TrapActivator playerActivator;
        [SerializeField] private ActivatorBot activatorBot;
        [SerializeField] private CinemachineCamera playerCamera;
        [SerializeField] private RoleCameraViews roleCameraViews;

        [Header("Keys")]
        [SerializeField] private Key runnerKey = Key.Digit1;
        [SerializeField] private Key activatorKey = Key.Digit2;
        [SerializeField] private Key restartKey = Key.R;
        [SerializeField] private Key roleMenuKey = Key.Escape;

        public RoundState State { get; private set; }
        public RoundWinner Winner { get; private set; }
        public PlayerRole Role { get; private set; }
        public int Round { get; private set; }
        public int RunnerCount => _runners.Count;
        public int RunnersAlive => CountAlive();
        public float TimeLeft => Mathf.Max(0f, _stateEnd - Time.time);
        public float TimeInState => Time.time - _stateStart;
        public IReadOnlyList<RunnerHealth> Runners => _runners;
        public RunnerHealth PlayerRunner => playerRunner;
        public TrapActivator PlayerActivator => playerActivator;
        public CinemachineCamera PlayerCamera => roleCameraViews != null ? roleCameraViews.ActiveCamera : playerCamera;

        public event System.Action<RoundState> StateChanged;

        private readonly List<RunnerHealth> _runners = new List<RunnerHealth>();
        private TrapActivator[] _activators = System.Array.Empty<TrapActivator>();
        private Trap[] _traps;
        private BotIdentity[] _bots;
        private FinishLine _finish;
        private float _stateStart;
        private float _stateEnd;
        private int _match;

        private bool BotDirects => Role == PlayerRole.Runner && activatorBot != null;

        private void Awake()
        {
            _traps = FindObjectsByType<Trap>();
            _bots = FindObjectsByType<BotIdentity>();
            _finish = FindAnyObjectByType<FinishLine>();
            CollectParticipants();
        }

        private void OnEnable()
        {
            if (_finish != null) _finish.RunnerFinished += OnRunnerFinished;
        }

        private void OnDisable()
        {
            if (_finish != null) _finish.RunnerFinished -= OnRunnerFinished;
            SetDeathListeners(false);
        }

        private void Start()
        {
            if (TryRoleFromCommandLine(out PlayerRole role)) ChooseRole(role);
            else OpenRoleMenu();
        }

        // Teszteléshez: "-role runner" vagy "-role activator" a parancssorban kihagyja a menüt.
        private static bool TryRoleFromCommandLine(out PlayerRole role)
        {
            role = PlayerRole.Runner;
            string[] args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] != "-role") continue;

                if (args[i + 1] == "runner") return true;
                if (args[i + 1] != "activator") return false;

                role = PlayerRole.Activator;
                return true;
            }

            return false;
        }

        private void Update()
        {
            if (State == RoundState.RoleSelect)
            {
                if (Pressed(runnerKey)) ChooseRole(PlayerRole.Runner);
                else if (Pressed(activatorKey)) ChooseRole(PlayerRole.Activator);
                return;
            }

            if (Pressed(roleMenuKey))
            {
                OpenRoleMenu();
                return;
            }

            if (Pressed(restartKey))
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

        public void OpenRoleMenu()
        {
            SetFrozen(true);
            Enter(RoundState.RoleSelect, float.PositiveInfinity);
        }

        // a nem választott szerep játékos-karaktere kikerül a játékból, helyette bot játszik
        public void ChooseRole(PlayerRole role)
        {
            Role = role;

            if (playerRunner != null) playerRunner.gameObject.SetActive(role == PlayerRole.Runner);
            // az activator karakter mindkét szerepnél pályán van: vagy a játékos, vagy az ActivatorBot irányítja
            if (playerActivator != null)
            {
                playerActivator.gameObject.SetActive(role == PlayerRole.Activator || activatorBot != null);
                if (activatorBot != null && role == PlayerRole.Runner) activatorBot.TakeControl(playerActivator);
                else if (activatorBot != null) activatorBot.ReleaseControl(playerActivator);
            }

            Transform followed = role == PlayerRole.Runner
                ? playerRunner != null ? playerRunner.transform : null
                : playerActivator != null ? playerActivator.transform : null;

            if (roleCameraViews != null)
                roleCameraViews.Select(role, followed);
            else if (playerCamera != null && followed != null)
                playerCamera.Follow = followed;

            CollectParticipants();
            AssignColors();
            AssignProfiles();
            DeathMemory.Shared.Clear();
            if (BloodSplatter.Active != null) BloodSplatter.Active.Clear();
            Round = 0;
            StartRound();
        }

        private void StartRound()
        {
            Round++;
            Winner = RoundWinner.None;

            foreach (Trap trap in _traps)
                trap.ResetTrap();

            // előbb a mag: a botok újraéledéskor már ebből sorsolnak
            foreach (BotIdentity bot in _bots)
                bot.Reseed(matchSeed + Round);

            foreach (RunnerHealth runner in _runners)
                runner.Respawn();

            foreach (TrapActivator activator in _activators)
            {
                RunnerHealth body = activator.GetComponent<RunnerHealth>();
                if (body != null) body.Respawn();
            }

            if (BloodSplatter.Active != null) BloodSplatter.Active.ClearDrops();

            if (BotDirects)
                activatorBot.BeginRound(_runners, matchSeed + Round, Round == 1);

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

        // Csak az aktív objektumokat gyűjti, így a kikapcsolt játékos-karakter nem számít.
        // Az activator is futó-prefabból készül, de nem versenyez.
        private void CollectParticipants()
        {
            SetDeathListeners(false);
            _runners.Clear();

            foreach (RunnerHealth runner in FindObjectsByType<RunnerHealth>())
            {
                if (runner.GetComponent<TrapActivator>() == null)
                    _runners.Add(runner);
            }

            _activators = FindObjectsByType<TrapActivator>();
            SetDeathListeners(true);
        }

        // Egyenletesen elosztott árnyalatok, hogy a futók jól megkülönböztethetők legyenek;
        // a kiinduló árnyalat a magból és a meccs sorszámából jön: meccsenként más, de ismételhető.
        private void AssignColors()
        {
            _match++;
            var random = new System.Random(matchSeed + _match * 7919);
            float offset = (float)random.NextDouble();
            int botIndex = 0;
            int botCount = _runners.Count - (_runners.Contains(playerRunner) ? 1 : 0);

            if (playerActivator != null && playerActivator.TryGetComponent(out RunnerAppearance activatorAppearance))
                activatorAppearance.SetColor(RunnerAppearance.ActivatorColor);

            foreach (RunnerHealth runner in _runners)
            {
                if (runner == playerRunner)
                {
                    if (runner.TryGetComponent(out RunnerAppearance playerAppearance))
                        playerAppearance.SetColor(RunnerAppearance.PlayerRunnerColor);
                    continue;
                }

                // A botok színköréből kimarad az activator borostyán árnyalata.
                float hue = (0.18f + Mathf.Repeat(offset + (float)botIndex++ / botCount, 1f) * 0.9f) % 1f;
                if (runner.TryGetComponent(out RunnerAppearance appearance))
                    appearance.SetColor(Color.HSVToRGB(hue, colorSaturation, colorBrightness));
            }
        }

        // Keverés után sorban osztja ki, így minden profil előfordul, ha van elég bot.
        private void AssignProfiles()
        {
            if (botProfiles == null || botProfiles.Length == 0) return;

            var random = new System.Random(matchSeed + _match * 104729);
            BotProfile[] order = (BotProfile[])botProfiles.Clone();
            for (int i = order.Length - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (order[i], order[j]) = (order[j], order[i]);
            }

            for (int i = 0; i < _bots.Length; i++)
                _bots[i].SetProfile(order[i % order.Length]);
        }

        private void SetDeathListeners(bool listen)
        {
            foreach (RunnerHealth runner in _runners)
            {
                runner.Died -= OnRunnerDied;
                if (listen) runner.Died += OnRunnerDied;
            }
        }

        // Visszaszámlálás alatt, a kör végén és a menüben senki nem mozoghat és nem süthet el csapdát.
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

            if (activatorBot != null)
                activatorBot.enabled = !frozen && BotDirects;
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

        public void QuitGame()
        {
    #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
    #else
            Application.Quit();
    #endif
        }

        private static bool Pressed(Key key)
        {
            return Keyboard.current != null && Keyboard.current[key].wasPressedThisFrame;
        }
    }
}
