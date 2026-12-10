using UnityEngine;

namespace Deathrun
{
    public class RunnerAppearance : MonoBehaviour
    {
        public static readonly Color PlayerRunnerColor = new Color32(225, 244, 255, 255);
        public static readonly Color ActivatorColor = new Color32(255, 180, 92, 255);

        private SpriteRenderer[] _renderers;

        // az égett test színe
        private static readonly Color Charred = new Color(0.08f, 0.06f, 0.05f);

        public Color Color { get; private set; } = Color.white;

        private void Awake()
        {
            _renderers = GetComponentsInChildren<SpriteRenderer>(true);
        }

        public void SetColor(Color color)
        {
            Color = color;
            Tint(color);
        }

        // 0 = a saját színe, 1 = teljesen elszenesedett
        public void Char(float amount) => Tint(Color.Lerp(Color, Charred, amount));

        private void Tint(Color color)
        {
            foreach (SpriteRenderer sprite in _renderers)
                sprite.color = color;
        }
    }
}
