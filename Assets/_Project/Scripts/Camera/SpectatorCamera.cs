using UnityEngine;
using UnityEngine.InputSystem;

namespace Deathrun
{
    // Ha a játékos futója meghal, a kamera egy még élő futót követ, és váltogatni lehet köztük.
    [RequireComponent(typeof(GameManager))]
    public class SpectatorCamera : MonoBehaviour
    {
        [SerializeField] private Key previousKey = Key.Q;
        [SerializeField] private Key nextKey = Key.E;

        private GameManager _game;
        private int _index = -1;

        public bool IsSpectating { get; private set; }
        public RunnerHealth Target { get; private set; }

        private void Awake()
        {
            _game = GetComponent<GameManager>();
        }

        private void LateUpdate()
        {
            RunnerHealth player = _game.PlayerRunner;
            bool playerOut = _game.Role == PlayerRole.Runner && player != null && !player.IsAlive;

            if (!playerOut)
            {
                if (IsSpectating && _game.Role == PlayerRole.Runner) Follow(player);
                IsSpectating = false;
                Target = null;
                return;
            }

            IsSpectating = true;

            if (Pressed(nextKey)) Step(1);
            else if (Pressed(previousKey)) Step(-1);
            else if (Target == null || !Target.IsAlive) Step(1);
        }

        private void Step(int direction)
        {
            var runners = _game.Runners;
            for (int i = 1; i <= runners.Count; i++)
            {
                int index = ((_index + direction * i) % runners.Count + runners.Count) % runners.Count;
                if (!runners[index].IsAlive) continue;

                _index = index;
                Target = runners[index];
                Follow(Target);
                return;
            }
        }

        private void Follow(RunnerHealth runner)
        {
            if (runner != null && _game.PlayerCamera != null)
                _game.PlayerCamera.Follow = runner.transform;
        }

        private static bool Pressed(Key key)
        {
            return Keyboard.current != null && Keyboard.current[key].wasPressedThisFrame;
        }
    }
}
