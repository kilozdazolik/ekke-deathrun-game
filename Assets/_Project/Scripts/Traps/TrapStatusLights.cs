using UnityEngine;

namespace Deathrun
{
    [DisallowMultipleComponent]
    public sealed class TrapStatusLights : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer[] lights;

        private static readonly Color Armed = new(0.82f, 0.29f, 0.19f, 0.8f);
        private static readonly Color Striking = new(1f, 0.36f, 0.21f, 1f);
        private static readonly Color Spent = new(0.42f, 0.43f, 0.45f, 0.4f);
        private Trap _trap;

        private void Awake() => _trap = GetComponent<Trap>();

        private void LateUpdate()
        {
            if (_trap == null || lights == null) return;
            Color signal = GetColor(_trap, _trap.IsDangerous);
            foreach (SpriteRenderer light in lights)
                if (light != null) light.color = signal;
        }

        internal static Color GetColor(Trap trap, bool active)
        {
            if (!active) return trap.CanActivate ? Armed : Spent;

            float elapsed = Time.time - trap.ActivationTime;
            Color signal = Striking;
            signal.a *= 0.8f + 0.2f * Mathf.Cos(elapsed * Mathf.PI * 4f);
            return signal;
        }
    }
}
