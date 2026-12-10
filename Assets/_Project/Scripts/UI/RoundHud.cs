using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deathrun
{
    public class RoundHud : MonoBehaviour
    {
        private const float InfoWidth = 352f;
        private const float InfoHeight = 92f;

        [SerializeField] private TMP_Text centerText;
        [SerializeField] private TMP_Text infoText;
        [SerializeField] private float goMessageSeconds = 0.8f;

        private GameManager _game;
        private SpectatorCamera _spectator;
        private Image _centerPanel;
        private Image _infoPanel;
        // a kiírt állapot lenyomata: a szöveget csak akkor építi újra, ha ez változik
        private int _shown = int.MinValue;

        private void Awake()
        {
            _game = FindAnyObjectByType<GameManager>();
            _spectator = FindAnyObjectByType<SpectatorCamera>();
            if (_game == null)
                Debug.LogError($"{name}: nincs GameManager a scene-ben.", this);

            if (centerText != null)
                _centerPanel = ConfigurePanel(centerText, "Round banner", new Vector2(0.5f, 0.76f),
                    new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(360f, 100f),
                    TextAlignmentOptions.Center, 32f);
            if (infoText != null)
                _infoPanel = ConfigurePanel(infoText, "Round status panel", new Vector2(0f, 1f),
                    new Vector2(0f, 1f), new Vector2(16f, -16f), new Vector2(InfoWidth, InfoHeight),
                    TextAlignmentOptions.Left, 22f);
        }

        private void LateUpdate()
        {
            if (_game == null) return;

            bool canFire = _game.State == RoundState.Running && _game.Role == PlayerRole.Activator
                && _game.PlayerActivator != null && _game.PlayerActivator.FindNearestUsableTrap() != null;
            int state = Fingerprint(canFire);
            if (state == _shown) return;
            _shown = state;

            if (centerText != null)
            {
                centerText.text = CenterMessage();
                _centerPanel.enabled = centerText.text.Length > 0;
            }

            if (infoText != null)
            {
                RunnerHealth watched = WatchedRunner();
                infoText.text = InfoMessage(watched, canFire);
                _infoPanel.enabled = infoText.text.Length > 0;
                float extraHeight = watched != null || canFire ? 27f : 0f;
                var size = new Vector2(InfoWidth, InfoHeight + extraHeight);
                _infoPanel.rectTransform.sizeDelta = size;
                infoText.rectTransform.sizeDelta = size;
            }
        }

        private RunnerHealth WatchedRunner() =>
            _spectator != null && _spectator.IsSpectating && _spectator.Target != null
                && _spectator.Target.IsAlive ? _spectator.Target : null;

        private int Fingerprint(bool canFire)
        {
            int countdown = _game.State == RoundState.Countdown ? Mathf.CeilToInt(_game.TimeLeft) : 0;
            bool go = _game.State == RoundState.Running && _game.TimeInState < goMessageSeconds;

            return System.HashCode.Combine(
                System.HashCode.Combine(_game.State, _game.Winner, _game.Role, countdown, go),
                System.HashCode.Combine(_game.Round, _game.RunnersAlive, _game.RunnerCount, WatchedRunner(), canFire));
        }

        private string CenterMessage()
        {
            switch (_game.State)
            {
                case RoundState.RoleSelect:
                    return "";
                case RoundState.Countdown:
                    return $"<size=16><color=#B8CEDD>{_game.Round}. KÖR</color></size>\n<b>{Mathf.Max(1, Mathf.CeilToInt(_game.TimeLeft))}</b>";
                case RoundState.Running:
                    return _game.TimeInState < goMessageSeconds ? "<b>RAJT!</b>" : "";
                default:
                    string winner = _game.Winner == RoundWinner.Runners
                        ? Colored("A futók nyertek", RunnerAppearance.PlayerRunnerColor)
                        : Colored("Az activator nyert", RunnerAppearance.ActivatorColor);
                    return $"<size=16><color=#B8CEDD>KÖR VÉGE</color></size>\n<b>{winner}</b>";
            }
        }

        private string InfoMessage(RunnerHealth watched, bool canFire)
        {
            if (_game.State == RoundState.RoleSelect) return "";

            string role = _game.Role == PlayerRole.Runner
                ? Colored("Futó", RunnerAppearance.PlayerRunnerColor)
                : Colored("Activator", RunnerAppearance.ActivatorColor);
            string text = $"<b>{_game.Round}. kör</b>  /  {role}\n"
                          + $"Élő futók  <b>{_game.RunnersAlive}/{_game.RunnerCount}</b>\n"
                          + "<size=17><color=#B8CEDD>R új kör   Esc szerepválasztás</color></size>";

            if (watched != null)
            {
                string runner = watched.TryGetComponent(out BotIdentity bot)
                    ? $"Bot {bot.Index + 1}" : "Futó";
                if (watched.TryGetComponent(out RunnerAppearance appearance))
                    runner = Colored(runner, Color.Lerp(appearance.Color, Color.white, 0.35f));
                text += $"\nNézed: {runner}   <size=17><color=#B8CEDD>Q/E váltás</color></size>";
            }

            if (canFire)
                text += "\n<b><color=#FFB45C>E · Elsütés</color></b>";

            return text;
        }

        private static string Colored(string label, Color color) =>
            $"<color=#{ColorUtility.ToHtmlStringRGB(color)}>{label}</color>";

        private static Image ConfigurePanel(TMP_Text text, string panelName, Vector2 anchor,
            Vector2 pivot, Vector2 position, Vector2 size, TextAlignmentOptions alignment, float fontSize)
        {
            var panel = new GameObject(panelName, typeof(RectTransform), typeof(Image));
            panel.layer = text.gameObject.layer;
            RectTransform background = (RectTransform)panel.transform;
            RectTransform label = text.rectTransform;
            background.SetParent(label.parent, false);
            background.SetSiblingIndex(label.GetSiblingIndex());

            foreach (RectTransform rect in new[] { background, label })
            {
                rect.anchorMin = rect.anchorMax = anchor;
                rect.pivot = pivot;
                rect.anchoredPosition = position;
                rect.sizeDelta = size;
            }

            var image = panel.GetComponent<Image>();
            image.color = new Color32(15, 24, 33, 230);
            image.raycastTarget = false;
            image.enabled = false;
            text.text = "";
            text.raycastTarget = false;
            text.alignment = alignment;
            text.fontSize = fontSize;
            text.color = new Color32(238, 246, 251, 255);
            text.margin = new Vector4(14f, 0f, 14f, 0f);
            return image;
        }
    }
}
