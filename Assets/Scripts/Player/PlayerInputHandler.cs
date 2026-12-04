using UnityEngine;
using UnityEngine.InputSystem;

namespace Blinkstrike
{
    public class PlayerInputHandler : MonoBehaviour
    {
        private InputAction _move;
        private InputAction _look;
        private InputAction _jump;
        private InputAction _dash;
        private InputAction _fire;

        public Vector2 Move => _move.ReadValue<Vector2>();
        public Vector2 Look => _look.ReadValue<Vector2>();
        public bool JumpPressed => _jump.WasPressedThisFrame();
        public bool DashPressed => _dash.WasPressedThisFrame();
        public bool FireHeld => _fire.IsPressed();

        private void Awake()
        {
            _move = new InputAction("Move", InputActionType.Value);
            _move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            _move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow")
                .With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow")
                .With("Right", "<Keyboard>/rightArrow");

            _look = new InputAction("Look", InputActionType.Value, "<Mouse>/delta");
            _jump = new InputAction("Jump", InputActionType.Button, "<Keyboard>/space");
            _dash = new InputAction("Dash", InputActionType.Button, "<Keyboard>/leftShift");
            _fire = new InputAction("Fire", InputActionType.Button, "<Mouse>/leftButton");
        }

        private void OnEnable()
        {
            _move.Enable();
            _look.Enable();
            _jump.Enable();
            _dash.Enable();
            _fire.Enable();
        }

        private void OnDisable()
        {
            _move.Disable();
            _look.Disable();
            _jump.Disable();
            _dash.Disable();
            _fire.Disable();
        }

        private void OnDestroy()
        {
            _move.Dispose();
            _look.Dispose();
            _jump.Dispose();
            _dash.Dispose();
            _fire.Dispose();
        }
    }
}

