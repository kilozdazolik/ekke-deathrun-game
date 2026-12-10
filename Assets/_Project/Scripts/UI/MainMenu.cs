using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Deathrun
{
    // A szerepválasztó menü: csak akkor látszik, amikor a GameManager szerepre vár.
    public class MainMenu : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private Button runnerButton;
        [SerializeField] private Button activatorButton;
        [SerializeField] private Button goreButton;
        [SerializeField] private TMP_Text goreLabel;
        [SerializeField] private Button quitButton;

        private GameManager _game;

        private void Awake()
        {
            _game = FindAnyObjectByType<GameManager>();
            if (_game == null)
                Debug.LogError($"{name}: nincs GameManager a scene-ben.", this);

            StyleMenu();
            panel.SetActive(false);
        }

        private void OnEnable()
        {
            runnerButton.onClick.AddListener(PlayAsRunner);
            activatorButton.onClick.AddListener(PlayAsActivator);
            goreButton.onClick.AddListener(ToggleGore);
            ShowGore();
            quitButton.onClick.AddListener(Quit);
        }

        private void OnDisable()
        {
            runnerButton.onClick.RemoveListener(PlayAsRunner);
            activatorButton.onClick.RemoveListener(PlayAsActivator);
            goreButton.onClick.RemoveListener(ToggleGore);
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

        private void ToggleGore()
        {
            GoreSettings.Enabled = !GoreSettings.Enabled;
            ShowGore();
        }

        private void ShowGore() => goreLabel.text = GoreSettings.Enabled
            ? "Vérhatások: be" : "Vérhatások: ki";

        private void Quit() => _game.QuitGame();

        private void StyleMenu()
        {
            var backdrop = panel.GetComponent<RectTransform>();
            backdrop.anchorMin = Vector2.zero;
            backdrop.anchorMax = Vector2.one;
            backdrop.offsetMin = backdrop.offsetMax = Vector2.zero;
            panel.GetComponent<Image>().color = new Color32(8, 15, 23, 186);

            var card = new GameObject("Role card", typeof(RectTransform), typeof(Image));
            card.layer = panel.layer;
            RectTransform cardRect = Center(card, backdrop, 0f, new Vector2(408f, 332f));
            card.GetComponent<Image>().color = new Color32(19, 30, 42, 255);

            AddLabel(cardRect, "Title", "EKKE DEATHRUN", 127f, 32f, FontStyles.Bold);
            AddLabel(cardRect, "Role prompt", "Válassz szerepet", 89f, 20f, FontStyles.Normal);

            StyleButton(cardRect, runnerButton, "1   Futó", 41f, RunnerAppearance.PlayerRunnerColor);
            StyleButton(cardRect, activatorButton, "2   Activator", -12f, RunnerAppearance.ActivatorColor);
            StyleButton(cardRect, goreButton, null, -76f, new Color32(192, 211, 224, 255));
            StyleButton(cardRect, quitButton, "Kilépés", -129f, new Color32(192, 211, 224, 255));
        }

        private void AddLabel(RectTransform parent, string objectName, string content, float y,
            float size, FontStyles style)
        {
            var labelObject = new GameObject(objectName, typeof(RectTransform), typeof(TextMeshProUGUI));
            labelObject.layer = panel.layer;
            Center(labelObject, parent, y, new Vector2(360f, 40f));
            var label = labelObject.GetComponent<TextMeshProUGUI>();
            label.font = goreLabel.font;
            label.text = content;
            label.fontSize = size;
            label.fontStyle = style;
            label.alignment = TextAlignmentOptions.Center;
            label.color = new Color32(226, 238, 247, 255);
            label.raycastTarget = false;
        }

        private static void StyleButton(RectTransform parent, Button button, string content,
            float y, Color textColor)
        {
            Center(button.gameObject, parent, y, new Vector2(344f, 44f));
            var label = button.GetComponentInChildren<TMP_Text>(true);
            if (content != null) label.text = content;
            label.fontSize = 22f;
            label.color = textColor;
            label.raycastTarget = false;

            if (button.targetGraphic is Image image)
            {
                image.sprite = null;
                image.type = Image.Type.Simple;
                image.color = Color.white;
            }

            button.transition = Selectable.Transition.ColorTint;
            ColorBlock colors = button.colors;
            colors.normalColor = new Color32(35, 53, 70, 255);
            colors.highlightedColor = colors.selectedColor = new Color32(51, 75, 94, 255);
            colors.pressedColor = new Color32(27, 43, 58, 255);
            button.colors = colors;
        }

        private static RectTransform Center(GameObject item, RectTransform parent, float y, Vector2 size)
        {
            var rect = (RectTransform)item.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(0f, y);
            rect.sizeDelta = size;
            return rect;
        }
    }
}
