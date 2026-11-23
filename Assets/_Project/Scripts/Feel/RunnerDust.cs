using UnityEngine;

namespace Deathrun
{
    // Por a futó lába alól: földet éréskor (az eséssel arányosan), ugráskor, falugráskor és csúszás közben.
    // Csak az IRunnerView-t olvassa, így hálózatról mozgatott futónál is működik.
    public class RunnerDust : MonoBehaviour
    {
        [SerializeField] private Transform feet;
        // ennél lassabb esés után nincs por
        [SerializeField] private float landSpeed = 4f;
        [SerializeField] private float slideRate = 25f;

        private IRunnerView _view;
        private RunnerHealth _health;
        private bool _wasGrounded = true;
        private bool _wasOnWall;
        private float _lastFallSpeed;
        private float _slidePending;
        private int _wallSide;

        private void Awake()
        {
            _view = GetComponent<IRunnerView>();
            _health = GetComponent<RunnerHealth>();
        }

        private void Update()
        {
            if (_view == null || _health != null && !_health.IsAlive) return;

            Vector2 at = feet != null ? (Vector2)feet.position : (Vector2)transform.position;
            Vector2 velocity = _view.Velocity;

            if (_view.IsGrounded && !_wasGrounded && _lastFallSpeed > landSpeed)
            {
                int count = Mathf.RoundToInt(Mathf.Lerp(4f, 12f, Mathf.InverseLerp(landSpeed, landSpeed * 3f, _lastFallSpeed)));
                DustEmitter.Puff(at, Vector2.left, 2f, count / 2);
                DustEmitter.Puff(at, Vector2.right, 2f, count - count / 2);
            }
            else if (!_view.IsGrounded && _wasGrounded && velocity.y > 1f)
            {
                DustEmitter.Puff(at, Vector2.up, 1f, 4);
            }

            if (_wasOnWall && !_view.IsOnWall && velocity.y > 1f)
                DustEmitter.Puff((Vector2)transform.position + Vector2.right * _wallSide * 0.3f, Vector2.right * -_wallSide, 1.5f, 5);

            if (_view.State == RunnerState.Sliding && _view.IsGrounded)
            {
                _slidePending += slideRate * Time.deltaTime;
                int drops = (int)_slidePending;
                _slidePending -= drops;
                if (drops > 0) DustEmitter.Puff(at, new Vector2(-Mathf.Sign(velocity.x), 0.6f), 1.5f, drops);
            }

            _wasGrounded = _view.IsGrounded;
            if (_view.IsOnWall) _wallSide = _view.WallSide;
            _wasOnWall = _view.IsOnWall;
            if (!_view.IsGrounded) _lastFallSpeed = -velocity.y;
        }
    }
}
