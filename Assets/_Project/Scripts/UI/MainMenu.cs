using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// A szerepválasztó menü: csak akkor látszik, amikor a GameManager szerepre vár.
public class MainMenu : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private Button runnerButton;
    [SerializeField] private Button activatorButton;
    [SerializeField] private Button quitButton;

    private GameManager _game;

    private void Awake()
    {
        _game = FindAnyObjectByType<GameManager>();
        if (_game == null)
            Debug.LogError($"{name}: nincs GameManager a scene-ben.", this);
    }

    private void OnEnable()
    {
        runnerButton.onClick.AddListener(PlayAsRunner);
        activatorButton.onClick.AddListener(PlayAsActivator);
        quitButton.onClick.AddListener(Quit);
    }

    private void OnDisable()
    {
        runnerButton.onClick.RemoveListener(PlayAsRunner);
        activatorButton.onClick.RemoveListener(PlayAsActivator);
        quitButton.onClick.RemoveListener(Quit);
    }

    private void Update()
    {
        bool show = _game != null && _game.State == RoundState.RoleSelect;
        if (panel.activeSelf == show) return;

        panel.SetActive(show);

        // billentyűzettel és kontrollerrel is legyen kijelölt gomb
        if (show && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(runnerButton.gameObject);
    }

    private void PlayAsRunner() => _game.ChooseRole(PlayerRole.Runner);

    private void PlayAsActivator() => _game.ChooseRole(PlayerRole.Activator);

    private void Quit() => _game.QuitGame();
}
