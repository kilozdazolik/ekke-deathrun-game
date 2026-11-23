using UnityEngine;

namespace Deathrun
{
    // Elsütéskor a híd elemei sorban megremegnek és lezuhannak; aki rajta áll, a mélybe esik.
    // Az elemek helye csak az elsütés óta eltelt időtől függ.
    public class CollapsingBridgeTrap : Trap
    {
        // a leesés sorrendjében; üresen a gyerekek balról jobbra
        [SerializeField] private Transform[] planks;
        [SerializeField] private float shakeTime = 0.3f;
        [SerializeField] private float interval = 0.12f;
        [SerializeField] private float shakeAmplitude = 0.05f;
        [SerializeField] private float fallGravity = 15f;
        // ennyi zuhanás után eltűnik
        [SerializeField] private float fallTime = 1.5f;

        private Vector3[] _rest;
        private Quaternion[] _restRotation;

        // a híd közepének leeséséig
        public override float StrikeDelay => shakeTime + interval * (planks.Length - 1) * 0.5f;

        private void Awake()
        {
            if (planks == null || planks.Length == 0) planks = ChildrenLeftToRight();

            _rest = new Vector3[planks.Length];
            _restRotation = new Quaternion[planks.Length];
            for (int i = 0; i < planks.Length; i++)
            {
                _rest[i] = planks[i].localPosition;
                _restRotation[i] = planks[i].localRotation;
            }
        }

        protected override void OnActivate() { }

        protected override void OnReset()
        {
            for (int i = 0; i < planks.Length; i++)
            {
                planks[i].gameObject.SetActive(true);
                planks[i].localPosition = _rest[i];
                planks[i].localRotation = _restRotation[i];
                SetCollidersEnabled(planks[i], true);
            }
        }

        private void Update()
        {
            if (float.IsNegativeInfinity(ActivationTime)) return;

            for (int i = 0; i < planks.Length; i++)
            {
                Transform plank = planks[i];
                float t = Elapsed - i * interval;
                if (t < 0f || !plank.gameObject.activeSelf) continue;

                if (t < shakeTime)
                {
                    plank.localPosition = _rest[i] + Vector3.right * (Mathf.Sin(t * 90f) * shakeAmplitude);
                    continue;
                }

                float fall = t - shakeTime;
                if (fall > fallTime)
                {
                    plank.gameObject.SetActive(false);
                    continue;
                }

                SetCollidersEnabled(plank, false);
                plank.localPosition = _rest[i] + Vector3.down * (0.5f * fallGravity * fall * fall);
                plank.localRotation = _restRotation[i] * Quaternion.Euler(0f, 0f, (i % 2 == 0 ? 1f : -1f) * 40f * fall);
            }
        }

        private Transform[] ChildrenLeftToRight()
        {
            var children = new Transform[transform.childCount];
            for (int i = 0; i < children.Length; i++)
                children[i] = transform.GetChild(i);

            System.Array.Sort(children, (a, b) => a.position.x.CompareTo(b.position.x));
            return children;
        }
    }
}
