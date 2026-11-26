using UnityEngine;

namespace Deathrun
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(MovingTrap))]
    public sealed class CrusherVisuals : MonoBehaviour
    {
        [SerializeField] private Transform rodMount;
        [SerializeField] private Transform rodEnd;
        [SerializeField] private SpriteRenderer rod;
        [SerializeField] private SpriteRenderer warningLight;
        [SerializeField] private SpriteRenderer controlLight;

        private MovingTrap _trap;

        private void Awake() => _trap = GetComponent<MovingTrap>();

        private void LateUpdate()
        {
            AlignRod();

            Color signal = TrapStatusLights.GetColor(_trap, _trap.IsDangerous);
            if (warningLight != null) warningLight.color = signal;
            if (controlLight != null) controlLight.color = signal;
        }

        private void AlignRod()
        {
            if (rod == null || rod.sprite == null || rodMount == null || rodEnd == null) return;

            Transform rodTransform = rod.transform;
            Transform parent = rodTransform.parent;
            Vector3 mount = parent.InverseTransformPoint(rodMount.position);
            Vector3 end = parent.InverseTransformPoint(rodEnd.position);
            Vector3 span = mount - end;
            rodTransform.localPosition = (mount + end) * 0.5f;
            rodTransform.localRotation = Quaternion.FromToRotation(Vector3.up, span);
            Vector3 scale = rodTransform.localScale;
            scale.y = span.magnitude / rod.sprite.bounds.size.y;
            rodTransform.localScale = scale;
        }
    }
}
