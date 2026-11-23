using UnityEngine;

namespace Deathrun
{
    public class PlayerRunnerInput : MonoBehaviour, IRunnerInput   
    {
        private GameControls _controls;                              

        private void Awake()                                         
        {
            _controls = new GameControls();
        }

        private void OnEnable()                                      
        {
            _controls.Runner.Enable();
        }

        private void OnDisable()
        {
            _controls.Runner.Disable();
        }

        public float Move => _controls.Runner.Move.ReadValue<float>();        
        public bool JumpPressed => _controls.Runner.Jump.WasPressedThisFrame();
        public bool SlideHeld => _controls.Runner.Slide.IsPressed();
    }
}
