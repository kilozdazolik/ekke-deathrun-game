using UnityEngine;

namespace Deathrun
{
    public abstract class Trap : MonoBehaviour
    {
        [Header("Usage")]
        [SerializeField] private bool reusable = false;   
        [SerializeField] private float cooldown = 3f;     

        [ContextMenu("Test Activate")]
        private void TestActivate() => Activate();

        [Header("Activation")]
        [SerializeField] private Transform button; 
        public Vector3 ButtonPosition => button != null ? button.position : transform.position;

        private bool _used;        
        private float _readyTime; 
        private Bounds? _strikeBounds;

        public bool CanActivate => reusable ? Time.time >= _readyTime : !_used;

        // A csapda mozgása csak ettől az egy időponttól függ, így később elég ezt átküldeni a hálózaton.
        public float ActivationTime { get; private set; } = float.NegativeInfinity;

        public virtual bool IsDangerous => false;
        public virtual float TimeUntilSafe => 0f;
        // az elsütéstől ennyi idő, amíg a csapda odaér, ahol megöl
        public virtual float StrikeDelay => 0f;

        // A csapda collidereinek tartománya x-ben: a pivot lehet a csapda szélén is.
        // A csapdák csak függőlegesen mozognak, így elég egyszer kiszámolni.
        public float StrikeX => StrikeBounds.center.x;
        public float StrikeXMin => StrikeBounds.min.x;
        public float StrikeXMax => StrikeBounds.max.x;

        private Bounds StrikeBounds
        {
            get
            {
                if (_strikeBounds == null) _strikeBounds = ColliderBounds();
                return _strikeBounds.Value;
            }
        }

        private Bounds ColliderBounds()
        {
            Collider2D[] colliders = GetComponentsInChildren<Collider2D>(true);
            if (colliders.Length == 0) return new Bounds(transform.position, Vector3.zero);

            Bounds bounds = colliders[0].bounds;
            for (int i = 1; i < colliders.Length; i++)
                bounds.Encapsulate(colliders[i].bounds);

            return bounds;
        }

        // végtelen, ha a csapda már soha nem süthető el
        public float TimeUntilReady
        {
            get
            {
                if (reusable) return Mathf.Max(0f, _readyTime - Time.time);
                return _used ? float.PositiveInfinity : 0f;
            }
        }

        public void Activate()
        {
            if (!CanActivate) return;

            _used = true;
            _readyTime = Time.time + cooldown;
            ActivationTime = Time.time;
            OnActivate();
        }

        protected abstract void OnActivate();

        public void ResetTrap()
        {
            _used = false;
            _readyTime = 0f;
            ActivationTime = float.NegativeInfinity;
            OnReset();
        }

        protected virtual void OnReset() { }

        private void OnDrawGizmos()
        {
            if (button == null) return;
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(button.position, transform.position);
            Gizmos.DrawWireSphere(button.position, 0.3f);
        }
    }
}
