using TMPro;
using UnityEngine;

public class RoundHud : MonoBehaviour
{
    [SerializeField] private TMP_Text centerText;
    [SerializeField] private TMP_Text infoText;
    [SerializeField] private float goMessageSeconds = 0.8f;

    private GameManager _game;

    private void Awake()
    {
        _game = FindAnyObjectByType<GameManager>();
        if (_game == null)
            Debug.LogError($"{name}: nincs GameManager a scene-ben.", this);
    }

    private void Update()
    {
        if (_game == null) return;

        centerText.text = CenterMessage();

        if (infoText != null)
            infoText.text = $"{_game.Round}. kör   Élő futók: {_game.RunnersAlive}/{_game.RunnerCount}";
    }

    private string CenterMessage()
    {
        switch (_game.State)
        {
            case RoundState.Countdown:
                return Mathf.CeilToInt(_game.TimeLeft).ToString();
            case RoundState.Running:
                return _game.TimeInState < goMessageSeconds ? "RAJT!" : "";
            default:
                return _game.Winner == RoundWinner.Runners ? "A futók nyertek!" : "Az activator nyert!";
        }
    }
}
