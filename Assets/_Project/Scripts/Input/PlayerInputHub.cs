using UnityEngine;
using UnityEngine.InputSystem;

namespace YemenTactical.Input
{
    public struct PlayerInputState
    {
        public Vector2 Move;
        public Vector2 LookDelta;
        public bool FireHeld;
        public bool FirePressedThisFrame;
        public bool AimHeld;
        public bool SprintHeld;
        public bool ReloadPressed;
        public bool JumpPressed;
        public bool CrouchTogglePressed;
        public bool ProneTogglePressed;
        public bool CameraTogglePressed;
        public bool InteractPressed;
        public bool NightVisionTogglePressed;
        public bool MedkitPressed;
        public bool ThrowGrenadePressed;
        public int WeaponSlotRequested; // -1 = none, 0..3 = slot index
        public float PeekAxis;          // -1 = Left, 0 = Center, +1 = Right
    }

    /// <summary>
    /// Unified zero-allocation input hub supporting customizable Android Touch HUD,
    /// Gyroscope aiming, Auto-Fire mode, and Bluetooth Gamepads via Unity Input System.
    /// </summary>
    public class PlayerInputHub : MonoBehaviour
    {
        [Header("Sensitivity & Control Preferences")]
        [SerializeField] private float touchLookSensitivity = 0.22f;
        [SerializeField] private float gamepadLookSensitivity = 140f;
        [SerializeField] private float gyroSensitivity = 1.6f;
        [SerializeField] private bool enableGyro = true;
        [SerializeField] private bool gyroOnlyWhileAiming = false;
        [SerializeField] private bool autoFireEnabled = false;

        // Touch state
        private Vector2 _touchMove;
        private Vector2 _touchLookBuffer;
        private bool _touchFire;
        private bool _touchAim;
        private bool _touchSprint;
        private float _touchPeek;

        // Latches consumed once per Update
        private bool _reloadLatch;
        private bool _jumpLatch;
        private bool _crouchLatch;
        private bool _proneLatch;
        private bool _camToggleLatch;
        private bool _interactLatch;
        private bool _nvgLatch;
        private bool _medkitLatch;
        private bool _grenadeLatch;
        private int _weaponSlotLatch = -1;
        private bool _prevFireHeld;

        private PlayerInputState _currentState;
        public PlayerInputState Current => _currentState;

        public float TouchSensitivity { get => touchLookSensitivity; set => touchLookSensitivity = Mathf.Clamp(value, 0.05f, 1.5f); }
        public float GyroSensitivity { get => gyroSensitivity; set => gyroSensitivity = Mathf.Clamp(value, 0.2f, 5f); }
        public bool AutoFireEnabled { get => autoFireEnabled; set => autoFireEnabled = value; }
        public bool EnableGyro { get => enableGyro; set => SetGyroEnabled(value); }

        private void OnEnable() => SetGyroEnabled(enableGyro);

        private void OnDisable()
        {
            var gyro = UnityEngine.InputSystem.Gyroscope.current;
            if (gyro != null && gyro.enabled)
                InputSystem.DisableDevice(gyro);
        }

        private void SetGyroEnabled(bool enabled)
        {
            enableGyro = enabled;
            var gyro = UnityEngine.InputSystem.Gyroscope.current;
            if (gyro == null) return;

            if (enabled) InputSystem.EnableDevice(gyro);
            else InputSystem.DisableDevice(gyro);
        }

        private void Update()
        {
            Vector2 move = _touchMove;
            Vector2 look = _touchLookBuffer * touchLookSensitivity;
            _touchLookBuffer = Vector2.zero;

            bool fire = _touchFire;
            bool aim = _touchAim;
            bool sprint = _touchSprint;
            float peek = _touchPeek;

            // Merge Bluetooth Gamepad seamlessly
            var pad = Gamepad.current;
            if (pad != null)
            {
                Vector2 padMove = pad.leftStick.ReadValue();
                if (padMove.sqrMagnitude > 0.04f) move = padMove;

                Vector2 padLook = pad.rightStick.ReadValue();
                if (padLook.sqrMagnitude > 0.02f)
                    look += padLook * (gamepadLookSensitivity * Time.deltaTime);

                if (pad.rightTrigger.ReadValue() > 0.35f) fire = true;
                if (pad.leftTrigger.ReadValue() > 0.35f) aim = true;
                if (pad.leftStickButton.isPressed) sprint = true;
                if (pad.buttonWest.wasPressedThisFrame) _reloadLatch = true;
                if (pad.buttonSouth.wasPressedThisFrame) _jumpLatch = true;
                if (pad.buttonEast.wasPressedThisFrame) _crouchLatch = true;
                if (pad.dpad.down.wasPressedThisFrame) _proneLatch = true;
                if (pad.dpad.up.wasPressedThisFrame) _camToggleLatch = true;
                if (pad.buttonNorth.wasPressedThisFrame) _interactLatch = true;
                if (pad.dpad.right.wasPressedThisFrame) _nvgLatch = true;
                if (pad.dpad.left.wasPressedThisFrame) _medkitLatch = true;

                if (pad.leftShoulder.isPressed) peek = -1f;
                else if (pad.rightShoulder.isPressed) peek = 1f;
            }

            // Editor keyboard/mouse fallback for rapid PC testing inside Unity Editor
#if UNITY_EDITOR
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            if (kb != null)
            {
                Vector2 kbMove = new Vector2(
                    (kb.dKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed ? 1f : 0f),
                    (kb.wKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed ? 1f : 0f));
                if (kbMove.sqrMagnitude > 0.01f) move = kbMove.normalized;

                if (kb.leftShiftKey.isPressed) sprint = true;
                if (kb.rKey.wasPressedThisFrame) _reloadLatch = true;
                if (kb.spaceKey.wasPressedThisFrame) _jumpLatch = true;
                if (kb.cKey.wasPressedThisFrame) _crouchLatch = true;
                if (kb.zKey.wasPressedThisFrame) _proneLatch = true;
                if (kb.vKey.wasPressedThisFrame) _camToggleLatch = true;
                if (kb.fKey.wasPressedThisFrame) _interactLatch = true;
                if (kb.nKey.wasPressedThisFrame) _nvgLatch = true;
                if (kb.hKey.wasPressedThisFrame) _medkitLatch = true;
                if (kb.gKey.wasPressedThisFrame) _grenadeLatch = true;
                if (kb.qKey.isPressed) peek = -1f;
                else if (kb.eKey.isPressed) peek = 1f;

                if (kb.digit1Key.wasPressedThisFrame) _weaponSlotLatch = 0;
                else if (kb.digit2Key.wasPressedThisFrame) _weaponSlotLatch = 1;
                else if (kb.digit3Key.wasPressedThisFrame) _weaponSlotLatch = 2;
                else if (kb.digit4Key.wasPressedThisFrame) _weaponSlotLatch = 3;
            }
            if (mouse != null && Cursor.lockState == CursorLockMode.Locked)
            {
                look += mouse.delta.ReadValue() * 0.14f;
                if (mouse.leftButton.isPressed) fire = true;
                if (mouse.rightButton.isPressed) aim = true;
            }
#endif

            // Merge Gyroscope micro-aiming
            var gyro = UnityEngine.InputSystem.Gyroscope.current;
            if (enableGyro && gyro != null && gyro.enabled && (!gyroOnlyWhileAiming || aim))
            {
                Vector3 angVel = gyro.angularVelocity.ReadValue();
                look.x += -angVel.y * gyroSensitivity;
                look.y += angVel.x * gyroSensitivity;
            }

            int requestedSlot = _weaponSlotLatch;
            _weaponSlotLatch = -1;

            _currentState = new PlayerInputState
            {
                Move = Vector2.ClampMagnitude(move, 1f),
                LookDelta = look,
                FireHeld = fire,
                FirePressedThisFrame = fire && !_prevFireHeld,
                AimHeld = aim,
                SprintHeld = sprint,
                ReloadPressed = ConsumeLatch(ref _reloadLatch),
                JumpPressed = ConsumeLatch(ref _jumpLatch),
                CrouchTogglePressed = ConsumeLatch(ref _crouchLatch),
                ProneTogglePressed = ConsumeLatch(ref _proneLatch),
                CameraTogglePressed = ConsumeLatch(ref _camToggleLatch),
                InteractPressed = ConsumeLatch(ref _interactLatch),
                NightVisionTogglePressed = ConsumeLatch(ref _nvgLatch),
                MedkitPressed = ConsumeLatch(ref _medkitLatch),
                ThrowGrenadePressed = ConsumeLatch(ref _grenadeLatch),
                WeaponSlotRequested = requestedSlot,
                PeekAxis = peek
            };

            _prevFireHeld = fire;
        }

        private static bool ConsumeLatch(ref bool latch)
        {
            if (!latch) return false;
            latch = false;
            return true;
        }

        // --- Touch HUD Bindings ---
        public void SetTouchMove(Vector2 axis) => _touchMove = axis;
        public void AddTouchLookDelta(Vector2 pixelDelta) => _touchLookBuffer += pixelDelta;
        public void SetTouchFire(bool held) => _touchFire = held;
        public void SetTouchAim(bool held) => _touchAim = held;
        public void ToggleTouchAim() => _touchAim = !_touchAim;
        public void SetTouchSprint(bool held) => _touchSprint = held;
        public void SetTouchPeek(float axis) => _touchPeek = Mathf.Clamp(axis, -1f, 1f);
        public void TriggerReload() => _reloadLatch = true;
        public void TriggerJump() => _jumpLatch = true;
        public void TriggerCrouch() => _crouchLatch = true;
        public void TriggerProne() => _proneLatch = true;
        public void TriggerCameraSwitch() => _camToggleLatch = true;
        public void TriggerInteract() => _interactLatch = true;
        public void TriggerNightVision() => _nvgLatch = true;
        public void TriggerMedkit() => _medkitLatch = true;
        public void TriggerGrenade() => _grenadeLatch = true;
        public void SelectWeaponSlot(int slotIndex) => _weaponSlotLatch = slotIndex;
    }
}
