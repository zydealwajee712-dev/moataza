using System;
using UnityEngine;
using YemenTactical.Core;
using YemenTactical.Input;

namespace YemenTactical.Player
{
    public enum PlayerStance { Standing, Crouching, Prone }

    [RequireComponent(typeof(CharacterController))]
    public class TacticalPlayerController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private PlayerInputHub inputHub;
        [SerializeField] private PlayerHealth playerHealth;
        [SerializeField] private Transform cameraPivot;
        [SerializeField] private LayerMask obstacleMask = ~0;

        [Header("Movement Speeds (m/s)")]
        [SerializeField] private float walkSpeed = 4.2f;
        [SerializeField] private float sprintSpeed = 6.6f;
        [SerializeField] private float crouchSpeed = 2.6f;
        [SerializeField] private float proneSpeed = 1.4f;
        [SerializeField] private float adsSpeedMultiplier = 0.65f;
        [SerializeField] private float jumpHeight = 1.15f;
        [SerializeField] private float gravity = -22f;

        [Header("Stance Collider Heights")]
        [SerializeField] private float standHeight = 1.82f;
        [SerializeField] private float crouchHeight = 1.18f;
        [SerializeField] private float proneHeight = 0.58f;
        [SerializeField] private float stanceLerpSpeed = 10f;

        [Header("Peek / Lean")]
        [SerializeField] private float peekHorizontalOffset = 0.38f;
        [SerializeField] private float peekRollAngle = 14f;
        [SerializeField] private float peekLerpSpeed = 12f;

        [Header("Footsteps & Interaction")]
        [SerializeField] private float baseStepInterval = 0.48f;
        [SerializeField] private float interactRange = 3.0f;

        private CharacterController _cc;
        private PlayerStance _stance = PlayerStance.Standing;
        private float _verticalVelocity;
        private float _yaw;
        private float _pitch;
        private float _currentPeek;
        private float _stepTimer;
        private Vector2 _recoilOffset;
        private bool _movementLocked;

        public PlayerStance CurrentStance => _stance;
        public float CurrentPeekNormalized => _currentPeek;
        public bool IsGrounded => _cc.isGrounded;
        public Transform CameraPivot => cameraPivot;

        public event Action<string, Vector3, float> OnFootstep;

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
            if (playerHealth == null) playerHealth = GetComponent<PlayerHealth>();
            _yaw = transform.eulerAngles.y;
        }

        public void SetMovementLocked(bool locked)
        {
            _movementLocked = locked;
            _cc.enabled = !locked;
        }

        private void Update()
        {
            if (_movementLocked || inputHub == null) return;
            if (playerHealth != null && !playerHealth.IsAlive) return;

            var input = inputHub.Current;

            if (input.MedkitPressed && playerHealth != null)
                playerHealth.TryUseMedkit();

            if (input.InteractPressed)
                TryInteract();

            HandleStanceInput(input);
            HandleRotationAndPeek(input);
            HandleMovement(input);
            UpdateColliderHeight();
        }

        private void TryInteract()
        {
            if (cameraPivot == null) return;
            if (Physics.Raycast(cameraPivot.position, cameraPivot.forward, out RaycastHit hit, interactRange))
            {
                var interactable = hit.collider.GetComponentInParent<IInteractable>();
                interactable?.Interact(gameObject);
            }
        }

        private void HandleStanceInput(in PlayerInputState input)
        {
            if (input.CrouchTogglePressed)
                TrySetStance(_stance == PlayerStance.Crouching ? PlayerStance.Standing : PlayerStance.Crouching);
            else if (input.ProneTogglePressed)
                TrySetStance(_stance == PlayerStance.Prone ? PlayerStance.Standing : PlayerStance.Prone);
            else if (input.JumpPressed && _stance != PlayerStance.Standing)
                TrySetStance(PlayerStance.Standing);
        }

        private void TrySetStance(PlayerStance target)
        {
            float targetHeight = GetHeightForStance(target);
            if (targetHeight > _cc.height)
            {
                Vector3 bottom = transform.position + Vector3.up * _cc.radius;
                float checkDist = targetHeight - _cc.radius * 2f;
                if (Physics.SphereCast(bottom, _cc.radius * 0.9f, Vector3.up, out _, checkDist, obstacleMask))
                    return;
            }
            _stance = target;
        }

        private void HandleRotationAndPeek(in PlayerInputState input)
        {
            _yaw += input.LookDelta.x + _recoilOffset.x;
            _pitch = Mathf.Clamp(_pitch - input.LookDelta.y - _recoilOffset.y, -80f, 82f);
            _recoilOffset = Vector2.zero;

            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);

            float targetPeek = _stance == PlayerStance.Prone ? 0f : input.PeekAxis;
            _currentPeek = Mathf.Lerp(_currentPeek, targetPeek, Time.deltaTime * peekLerpSpeed);

            if (cameraPivot != null)
            {
                float eyeY = _cc.height - 0.16f;
                cameraPivot.localPosition = new Vector3(_currentPeek * peekHorizontalOffset, eyeY, 0f);
                cameraPivot.localRotation = Quaternion.Euler(_pitch, 0f, -_currentPeek * peekRollAngle);
            }
        }

        private void HandleMovement(in PlayerInputState input)
        {
            bool canSprint = input.SprintHeld && !input.AimHeld && _stance == PlayerStance.Standing && input.Move.y > 0.5f;
            float speed = _stance switch
            {
                PlayerStance.Prone => proneSpeed,
                PlayerStance.Crouching => crouchSpeed,
                _ => canSprint ? sprintSpeed : walkSpeed
            };
            if (input.AimHeld) speed *= adsSpeedMultiplier;

            Vector3 moveDir = transform.right * input.Move.x + transform.forward * input.Move.y;
            Vector3 horizontalVel = moveDir * speed;

            if (_cc.isGrounded)
            {
                if (_verticalVelocity < 0f) _verticalVelocity = -2f;
                if (input.JumpPressed && _stance == PlayerStance.Standing)
                    _verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
            }

            _verticalVelocity += gravity * Time.deltaTime;
            _cc.Move((horizontalVel + Vector3.up * _verticalVelocity) * Time.deltaTime);

            UpdateFootsteps(horizontalVel.magnitude, canSprint);
        }

        private void UpdateColliderHeight()
        {
            float targetH = GetHeightForStance(_stance);
            _cc.height = Mathf.Lerp(_cc.height, targetH, Time.deltaTime * stanceLerpSpeed);
            _cc.center = new Vector3(0f, _cc.height * 0.5f, 0f);
        }

        private void UpdateFootsteps(float horizontalSpeed, bool sprinting)
        {
            if (!_cc.isGrounded || horizontalSpeed < 0.4f)
            {
                _stepTimer = 0.15f;
                return;
            }

            float interval = baseStepInterval * (walkSpeed / Mathf.Max(horizontalSpeed, 1f));
            _stepTimer -= Time.deltaTime;
            if (_stepTimer > 0f) return;

            _stepTimer = interval;
            string surfaceTag = "Stone";
            if (Physics.Raycast(transform.position + Vector3.up * 0.2f, Vector3.down, out RaycastHit hit, 0.7f, obstacleMask))
                surfaceTag = hit.collider.tag;

            float loudness = sprinting ? 14f : (_stance == PlayerStance.Standing ? 7f : 2.5f);
            OnFootstep?.Invoke(surfaceTag, transform.position, loudness);
            CombatNoiseBus.Emit(transform.position, loudness, NoiseType.Footstep, gameObject);
        }

        private float GetHeightForStance(PlayerStance stance) => stance switch
        {
            PlayerStance.Crouching => crouchHeight,
            PlayerStance.Prone => proneHeight,
            _ => standHeight
        };

        public void ApplyRecoilKick(Vector2 kickDegrees) => _recoilOffset += kickDegrees;
    }
}
