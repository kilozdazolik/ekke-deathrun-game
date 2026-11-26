using UnityEngine;

namespace Deathrun
{
    // A halál típusát a kamera eltérő erősségű rázással jelzi.
    public class DeathFeedback : MonoBehaviour
    {
        [System.Serializable]
        private struct Feel
        {
            public DeathCause Cause;
            public float Shake;
            // látható halálnál, ha nem a saját futóé
            public float HitStop;
        }

        [SerializeField] private bool slowGameOnDeath;
        [SerializeField] private float ownDeathHitStop = 0.12f;
        [SerializeField] private Feel[] feels =
        {
            new Feel { Cause = DeathCause.Crush, Shake = 0.35f, HitStop = 0.06f },
            new Feel { Cause = DeathCause.Slice, Shake = 0.25f, HitStop = 0.05f },
            new Feel { Cause = DeathCause.Spikes, Shake = 0.2f },
            new Feel { Cause = DeathCause.Pierce, Shake = 0.15f },
            new Feel { Cause = DeathCause.Generic, Shake = 0.15f },
            new Feel { Cause = DeathCause.Burn, Shake = 0.1f }
        };

        private GameManager _game;
        private Camera _camera;

        private void Awake()
        {
            _game = FindAnyObjectByType<GameManager>();
        }

        private void OnEnable() => RunnerHealth.AnyDied += OnDied;

        private void OnDisable() => RunnerHealth.AnyDied -= OnDied;

        private void OnDied(RunnerHealth runner)
        {
            Feel feel = FeelOf(runner.LastCause);
            Vector2 position = runner.transform.position;
            CameraShake.At(position, feel.Shake);

            if (!slowGameOnDeath) return;

            if (_game != null && runner == _game.PlayerRunner)
                HitStop.Trigger(ownDeathHitStop);
            else if (IsVisible(position))
                HitStop.Trigger(feel.HitStop);
        }

        private Feel FeelOf(DeathCause cause)
        {
            foreach (Feel feel in feels)
            {
                if (feel.Cause == cause) return feel;
            }

            return default;
        }

        private bool IsVisible(Vector2 position)
        {
            if (_camera == null) _camera = Camera.main;
            if (_camera == null) return false;

            Vector3 viewport = _camera.WorldToViewportPoint(position);
            return viewport.x is >= 0f and <= 1f && viewport.y is >= 0f and <= 1f;
        }
    }
}
