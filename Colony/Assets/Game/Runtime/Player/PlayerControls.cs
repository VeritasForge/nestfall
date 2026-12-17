using System;
using System.Collections.Generic;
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
        readonly InputAction[] _weaponKeys;
        readonly InputAction _sensitivityDown;
        readonly InputAction _sensitivityUp;
        readonly InputAction _aim;
        readonly InputAction _grenade;
        readonly InputAction _map;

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
            _weaponKeys = new InputAction[4];   // 1·2·3은 총, 4는 칼
            for (int i = 0; i < _weaponKeys.Length; i++)
                _weaponKeys[i] = new InputAction("Weapon" + (i + 1), InputActionType.Button, "<Keyboard>/" + (i + 1));
            _sensitivityDown = new InputAction("SensitivityDown", InputActionType.Button, "<Keyboard>/minus");
            _sensitivityUp = new InputAction("SensitivityUp", InputActionType.Button, "<Keyboard>/equals");
            _aim = new InputAction("Aim", InputActionType.Button, "<Mouse>/rightButton");
            _grenade = new InputAction("Grenade", InputActionType.Button, "<Keyboard>/g");
            _map = new InputAction("Map", InputActionType.Button, "<Keyboard>/m");
        }

        // 이 입력들의 실제 키·버튼 경로(합성 바인딩의 W·A·S·D 포함). 조작법 화면과 맞는지 검사가 본다.
        public IEnumerable<string> BindingPaths
        {
            get
            {
                var actions = new List<InputAction>
                    { _move, _look, _jump, _dash, _fire, _reload, _melee, _sensitivityDown, _sensitivityUp, _aim, _grenade, _map };
                actions.AddRange(_weaponKeys);
                foreach (var action in actions)
                    foreach (var binding in action.bindings)
                        if (!binding.isComposite) yield return binding.path;
            }
        }

        public Vector2 Move => _move.ReadValue<Vector2>();
        public Vector2 LookDelta => _look.ReadValue<Vector2>();
        public bool JumpPressed => _jump.WasPressedThisFrame();
        public bool DashPressed => _dash.WasPressedThisFrame();
        public bool FireHeld => _fire.IsPressed();
        public bool ReloadPressed => _reload.WasPressedThisFrame();
        public bool MeleePressed => _melee.WasPressedThisFrame();
        public bool AimHeld => _aim.IsPressed();                    // 마우스 오른쪽 버튼(조준 모드)
        public bool GrenadePressed => _grenade.WasPressedThisFrame();
        public bool MapHeld => _map.IsPressed();                    // M을 누르는 동안 전체 지도
        // 이번 프레임에 누른 무기 숫자 키(1~3은 총, 4는 칼). 없으면 0.
        public int WeaponKeyPressed
        {
            get
            {
                for (int i = 0; i < _weaponKeys.Length; i++)
                    if (_weaponKeys[i].WasPressedThisFrame()) return i + 1;
                return 0;
            }
        }

        public bool SensitivityDownPressed => _sensitivityDown.WasPressedThisFrame();
        public bool SensitivityUpPressed => _sensitivityUp.WasPressedThisFrame();

        public void Enable()
        {
            _move.Enable(); _look.Enable(); _jump.Enable(); _dash.Enable();
            _fire.Enable(); _reload.Enable(); _melee.Enable();
            _sensitivityDown.Enable(); _sensitivityUp.Enable();
            _aim.Enable(); _grenade.Enable(); _map.Enable();
            foreach (var key in _weaponKeys) key.Enable();
        }

        public void Disable()
        {
            _move.Disable(); _look.Disable(); _jump.Disable(); _dash.Disable();
            _fire.Disable(); _reload.Disable(); _melee.Disable();
            _sensitivityDown.Disable(); _sensitivityUp.Disable();
            _aim.Disable(); _grenade.Disable(); _map.Disable();
            foreach (var key in _weaponKeys) key.Disable();
        }

        public void Dispose()
        {
            _move.Dispose(); _look.Dispose(); _jump.Dispose(); _dash.Dispose();
            _fire.Dispose(); _reload.Dispose(); _melee.Dispose();
            _sensitivityDown.Dispose(); _sensitivityUp.Dispose();
            _aim.Dispose(); _grenade.Dispose(); _map.Dispose();
            foreach (var key in _weaponKeys) key.Dispose();
        }
    }
}
