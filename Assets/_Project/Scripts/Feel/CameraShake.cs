using Unity.Cinemachine;
using UnityEngine;

namespace Deathrun
{
    // Képernyőrázás: a hatás helyéről indul, és a távolsággal gyengül, így a messzi halál alig rázza a képet.
    // A kamerán egy CinemachineImpulseListener veszi.
    [RequireComponent(typeof(CinemachineImpulseSource))]
    public class CameraShake : MonoBehaviour
    {
        [SerializeField] private float duration = 0.25f;
        // ennyi méteren túl már nem érezni
        [SerializeField] private float reach = 20f;

        private static CameraShake _active;
        private CinemachineImpulseSource _source;

        private void Awake()
        {
            _source = GetComponent<CinemachineImpulseSource>();
            CinemachineImpulseDefinition impulse = _source.ImpulseDefinition;
            impulse.ImpulseType = CinemachineImpulseDefinition.ImpulseTypes.Dissipating;
            impulse.ImpulseShape = CinemachineImpulseDefinition.ImpulseShapes.Bump;
            impulse.ImpulseDuration = duration;
            impulse.DissipationDistance = reach;
        }

        private void OnEnable() => _active = this;

        private void OnDisable()
        {
            if (_active == this) _active = null;
        }

        public static void At(Vector2 position, float strength)
        {
            if (_active == null || strength <= 0f) return;

            Vector2 direction = Random.insideUnitCircle.normalized;
            _active._source.GenerateImpulseAtPositionWithVelocity(position, direction * strength);
        }
    }
}
