using UnityEngine;

namespace Deathrun
{
    // Rövid megállás egy nagy ütésnél: néhány századmásodpercre szinte megáll az idő.
    // Csak látvány; a hálózati játékban kliensenként, helyben futna.
    public class HitStop : MonoBehaviour
    {
        private const float SlowScale = 0.05f;
        // két megállás között legalább ennyi idő teljen el, hogy sok halálnál ne akadozzon
        private const float Cooldown = 0.3f;

        private static HitStop _active;
        private float _until;
        private float _readyAt;
        private bool _stopped;

        private void OnEnable() => _active = this;

        private void OnDisable()
        {
            if (_active == this) _active = null;
            Release();
        }

        public static void Trigger(float seconds)
        {
            if (_active != null) _active.Begin(seconds);
        }

        private void Begin(float seconds)
        {
            // ha valami más már lassítja vagy megállította az időt (menü, teszt), nem nyúl hozzá
            if (seconds <= 0f || Time.unscaledTime < _readyAt || !_stopped && Time.timeScale != 1f) return;

            _until = Time.unscaledTime + seconds;
            _readyAt = _until + Cooldown;
            _stopped = true;
            Time.timeScale = SlowScale;
        }

        private void Update()
        {
            if (_stopped && Time.unscaledTime >= _until) Release();
        }

        private void Release()
        {
            if (!_stopped) return;

            _stopped = false;
            Time.timeScale = 1f;
        }
    }
}
