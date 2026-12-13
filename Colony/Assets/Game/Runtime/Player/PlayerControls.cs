using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Colony.Game
{
    // 키보드와 마우스 입력을 한곳에서 정의한다. 입력 자산 파일 없이 코드로 만든다.
    public sealed class PlayerControls : IDisposable
    {
        readonly InputAction _move;
        readonly InputAction _look;
        readonly InputAction _jump;
        readonly InputAction _dash;
        readonly InputAction _fire;
        readonly InputAction _reload;
        readonly InputAction _melee;
        readonly InputAction _sensitivityDown;
        readonly InputAction _sensitivityUp;

        public PlayerControls()
        {
            _move = new InputAction("Move", InputActionType.Value);
            _move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            _look = new InputAction("Look", InputActionType.Value, "<Mouse>/delta");
            _jump = new InputAction("Jump", InputActionType.Button, "<Keyboard>/space");
            _dash = new InputAction("Dash", InputActionType.Button, "<Keyboard>/leftShift");
            _fire = new InputAction("Fire", InputActionType.Button, "<Mouse>/leftButton");
            _reload = new InputAction("Reload", InputActionType.Button, "<Keyboard>/r");
            _melee = new InputAction("Melee", InputActionType.Button, "<Keyboard>/f");
            _sensitivityDown = new InputAction("SensitivityDown", InputActionType.Button, "<Keyboard>/minus");
            _sensitivityUp = new InputAction("SensitivityUp", InputActionType.Button, "<Keyboard>/equals");
        }

        public Vector2 Move => _move.ReadValue<Vector2>();
        public Vector2 LookDelta => _look.ReadValue<Vector2>();
        public bool JumpPressed => _jump.WasPressedThisFrame();
        public bool DashPressed => _dash.WasPressedThisFrame();
        public bool FireHeld => _fire.IsPressed();
        public bool ReloadPressed => _reload.WasPressedThisFrame();
        public bool MeleePressed => _melee.WasPressedThisFrame();
        public bool SensitivityDownPressed => _sensitivityDown.WasPressedThisFrame();
        public bool SensitivityUpPressed => _sensitivityUp.WasPressedThisFrame();

        public void Enable()
        {
            _move.Enable(); _look.Enable(); _jump.Enable(); _dash.Enable();
            _fire.Enable(); _reload.Enable(); _melee.Enable();
            _sensitivityDown.Enable(); _sensitivityUp.Enable();
        }

        public void Disable()
        {
            _move.Disable(); _look.Disable(); _jump.Disable(); _dash.Disable();
            _fire.Disable(); _reload.Disable(); _melee.Disable();
            _sensitivityDown.Disable(); _sensitivityUp.Disable();
        }

        public void Dispose()
        {
            _move.Dispose(); _look.Dispose(); _jump.Dispose(); _dash.Dispose();
            _fire.Dispose(); _reload.Dispose(); _melee.Dispose();
            _sensitivityDown.Dispose(); _sensitivityUp.Dispose();
        }
    }
}
