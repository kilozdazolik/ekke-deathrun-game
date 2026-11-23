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
        // nyugalomban nem öl (például a sín végén parkoló, álló fűrész)
        [SerializeField] private bool harmlessAtRest;
        // képernyőrázás, amikor a mozgó rész a végállásba csapódik (például a prés)
        [SerializeField] private float impactShake;

        private Vector3 _hiddenPos;
        private bool _striking;

        private Vector3 ShownPos => _hiddenPos + (Vector3)direction.normalized * distance;
        private float StrikeDuration => riseTime + stayTime + lowerTime;

        public override bool IsDangerous => Elapsed < StrikeDuration;
        public override float TimeUntilSafe => Mathf.Max(0f, StrikeDuration - Elapsed);
        public override bool Sweeps => Mathf.Abs(direction.x) > Mathf.Abs(direction.y);
        // vízszintesen a sín közepén (a StrikeX-nél) ér oda, függőlegesen a teljes kitolásnál
        public override float StrikeDelay => Sweeps ? riseTime * 0.5f : riseTime;

        private void Awake()
        {
            _hiddenPos = movingPart.localPosition;
            // a letiltott collider befoglaló doboza üres, ezért előtte számoljuk ki
            _ = DangerBounds;
            if (harmlessAtRest) SetCollidersEnabled(movingPart, false);
        }

        protected override void OnActivate()
        {
            _striking = true;
            if (harmlessAtRest) SetCollidersEnabled(movingPart, true);
        }

        protected override void OnReset()
        {
            _striking = false;
            movingPart.localPosition = _hiddenPos;
            if (harmlessAtRest) SetCollidersEnabled(movingPart, false);
        }

        private void Update()
        {
            if (!_striking) return;

            bool wasRising = Elapsed - Time.deltaTime < riseTime;
            movingPart.localPosition = PositionAt(Elapsed);
            if (wasRising && Elapsed >= riseTime) CameraShake.At(movingPart.position, impactShake);
            _striking = IsDangerous;
            if (!_striking && harmlessAtRest) SetCollidersEnabled(movingPart, false);
        }

        // a mozgó rész végig a nyugalmi és a kitolt helye között: a mostani helyéből visszaszámolva
        protected override Bounds ComputeDangerBounds()
        {
            Transform parent = movingPart.parent;
            Vector3 hidden = parent.TransformPoint(_hiddenPos);
            Vector3 shown = parent.TransformPoint(ShownPos);

            Bounds bounds = ColliderBounds(movingPart);
            bounds.center += hidden - movingPart.position;
            Bounds end = bounds;
            end.center += shown - hidden;
            bounds.Encapsulate(end);
            return bounds;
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
