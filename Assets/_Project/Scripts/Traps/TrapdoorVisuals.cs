using UnityEngine;

namespace Deathrun
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(TrapdoorTrap))]
    public sealed class TrapdoorVisuals : MonoBehaviour
    {
        [SerializeField] private Transform hinge;
        [SerializeField] private SpriteRenderer swingingPanel;
        [SerializeField] private SpriteRenderer latchLight;
        [SerializeField] private SpriteRenderer controlLight;
        [SerializeField, Min(0.01f)] private float openingTime = 0.22f;
        [SerializeField, Range(0f, 90f)] private float openAngle = 85f;

        private TrapdoorTrap _trap;
        private Quaternion _closedRotation;

        private void Awake()
        {
            _trap = GetComponent<TrapdoorTrap>();
            if (hinge != null) _closedRotation = hinge.localRotation;
        }

        private void LateUpdate()
        {
            bool released = !float.IsNegativeInfinity(_trap.ActivationTime);
            float progress = released ? Mathf.Clamp01((Time.time - _trap.ActivationTime) / openingTime) : 0f;
            float remaining = 1f - progress;
            float swing = 1f - remaining * remaining;

            if (swingingPanel != null) swingingPanel.enabled = released;
            if (hinge != null) hinge.localRotation = _closedRotation * Quaternion.Euler(0f, 0f, -openAngle * swing);

            Color signal = TrapStatusLights.GetColor(_trap, released && progress < 1f);
            if (latchLight != null) latchLight.color = signal;
            if (controlLight != null) controlLight.color = signal;
        }
    }
}
