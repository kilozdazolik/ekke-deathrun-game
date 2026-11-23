using UnityEngine;

namespace Deathrun
{
    public class PlayerActivatorInput : MonoBehaviour, IActivatorInput
    {
        private GameControls _controls;

        private void Awake()
        {
            _controls = new GameControls();
        }

        private void OnEnable()
        {
            _controls.Activator.Enable();
        }

        private void OnDisable()
        {
            _controls.Activator.Disable();
        }

        public bool ActivatePressed => _controls.Activator.ActivateTrap.WasPressedThisFrame();
    }
}
