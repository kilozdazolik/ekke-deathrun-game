using TMPro;
using UnityEngine;

namespace Deathrun
{
    public class RoundHud : MonoBehaviour
    {
        [SerializeField] private TMP_Text centerText;
        [SerializeField] private TMP_Text infoText;
        [SerializeField] private float goMessageSeconds = 0.8f;

        private GameManager _game;
        private SpectatorCamera _spectator;
        // a kiírt állapot lenyomata: a szöveget csak akkor építi újra, ha ez változik
        private int _shown = int.MinValue;

        private void Awake()
        {
            _game = FindAnyObjectByType<GameManager>();
            _spectator = FindAnyObjectByType<SpectatorCamera>();
            if (_game == null)
                Debug.LogError($"{name}: nincs GameManager a scene-ben.", this);
        }

        private void Update()
        {
            if (_game == null) return;

            int state = Fingerprint();
            if (state == _shown) return;
            _shown = state;

            centerText.text = CenterMessage();

            if (infoText != null)
                infoText.text = InfoMessage();
        }

        private int Fingerprint()
        {
            RunnerHealth watched = _spectator != null && _spectator.IsSpectating ? _spectator.Target : null;
            int countdown = _game.State == RoundState.Countdown ? Mathf.CeilToInt(_game.TimeLeft) : 0;
            bool go = _game.State == RoundState.Running && _game.TimeInState < goMessageSeconds;

            return System.HashCode.Combine(
                System.HashCode.Combine(_game.State, _game.Winner, _game.Role, countdown, go),
                System.HashCode.Combine(_game.Round, _game.RunnersAlive, _game.RunnerCount, watched));
        }

        private string CenterMessage()
        {
            switch (_game.State)
            {
                case RoundState.RoleSelect:
                    return "";
                case RoundState.Countdown:
                    return Mathf.CeilToInt(_game.TimeLeft).ToString();
                case RoundState.Running:
                    return _game.TimeInState < goMessageSeconds ? "RAJT!" : "";
                default:
                    return _game.Winner == RoundWinner.Runners ? "A futók nyertek!" : "Az activator nyert!";
            }
        }

        private string InfoMessage()
        {
            if (_game.State == RoundState.RoleSelect) return "";

            string role = _game.Role == PlayerRole.Runner ? "Futó" : "Activator";
            string text = $"{_game.Round}. kör   {role}   Élő futók: {_game.RunnersAlive}/{_game.RunnerCount}\n"
                          + "R – új kör   Esc – szerepválasztás";

            if (_spectator != null && _spectator.IsSpectating && _spectator.Target != null)
                text += $"\nNézed: {_spectator.Target.name}   Q/E – váltás";

            return text;
        }
    }
}
