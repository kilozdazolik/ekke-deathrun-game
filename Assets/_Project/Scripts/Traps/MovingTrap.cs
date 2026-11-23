using UnityEngine;
using UnityEngine.Serialization;

namespace Deathrun
{
    public class MovingTrap : Trap
    {
        [FormerlySerializedAs("spikes")]     [SerializeField] private Transform movingPart;
        [FormerlySerializedAs("riseHeight")] [SerializeField] private float distance = 1f;
        [SerializeField] private float riseTime = 0.08f;
        [SerializeField] private float stayTime = 1f;
        [SerializeField] private float lowerTime = 0.5f;
        [SerializeField] private Vector2 direction = Vector2.up;

        private Vector3 _hiddenPos;
        private bool _striking;

        private Vector3 ShownPos => _hiddenPos + (Vector3)direction.normalized * distance;
        private float StrikeDuration => riseTime + stayTime + lowerTime;
        private float Elapsed => Time.time - ActivationTime;

        public override bool IsDangerous => Elapsed < StrikeDuration;
        public override float TimeUntilSafe => Mathf.Max(0f, StrikeDuration - Elapsed);
        public override float StrikeDelay => riseTime;

        private void Awake()
        {
            _hiddenPos = movingPart.localPosition;
        }

        protected override void OnActivate()
        {
            _striking = true;
        }

        protected override void OnReset()
        {
            _striking = false;
            movingPart.localPosition = _hiddenPos;
        }

        private void Update()
        {
            if (!_striking) return;

            movingPart.localPosition = PositionAt(Elapsed);
            _striking = IsDangerous;
        }

        // A hely csak az indítás óta eltelt időtől függ, nem attól, hány képkocka futott le közben.
        private Vector3 PositionAt(float elapsed)
        {
            if (elapsed < riseTime)
                return Vector3.Lerp(_hiddenPos, ShownPos, elapsed / riseTime);

            elapsed -= riseTime;
            if (elapsed < stayTime)
                return ShownPos;

            elapsed -= stayTime;
            if (elapsed < lowerTime)
                return Vector3.Lerp(ShownPos, _hiddenPos, elapsed / lowerTime);

            return _hiddenPos;
        }
    }
}
