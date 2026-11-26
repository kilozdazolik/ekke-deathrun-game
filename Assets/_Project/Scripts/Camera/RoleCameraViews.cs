using Unity.Cinemachine;
using UnityEngine;

namespace Deathrun
{
    [DisallowMultipleComponent]
    public sealed class RoleCameraViews : MonoBehaviour
    {
        [SerializeField] private Camera outputCamera;
        [SerializeField] private CinemachineCamera runnerCamera;
        [SerializeField] private CinemachineCamera activatorCamera;
        [SerializeField] private LayerMask activatorOnlyLayers;

        private RunnerDust _activatorDust;

        public CinemachineCamera ActiveCamera { get; private set; }

        private void Awake()
        {
            // Activator footsteps emit into a shared particle system, outside the actor's render layers.
            if (activatorCamera.Follow != null)
            {
                var dust = activatorCamera.Follow.GetComponentInChildren<RunnerDust>(true);
                if (dust != null && dust.enabled) _activatorDust = dust;
            }

            Select(PlayerRole.Runner, runnerCamera.Follow);
        }

        public void Select(PlayerRole role, Transform target)
        {
            bool showActivatorLane = role == PlayerRole.Activator;
            CinemachineCamera selected = showActivatorLane ? activatorCamera : runnerCamera;
            CinemachineCamera previous = showActivatorLane ? runnerCamera : activatorCamera;

            if (target != null) selected.Follow = target;
            selected.PreviousStateIsValid = false;
            ActiveCamera = selected;
            previous.enabled = false;
            selected.enabled = true;

            int privateLayers = activatorOnlyLayers.value;
            int mask = outputCamera.cullingMask;
            outputCamera.cullingMask = showActivatorLane ? mask | privateLayers : mask & ~privateLayers;
            if (_activatorDust != null) _activatorDust.enabled = showActivatorLane;
        }
    }
}
