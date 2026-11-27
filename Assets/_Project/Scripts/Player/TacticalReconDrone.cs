using System;
using UnityEngine;
using YemenTactical.Core;
using YemenTactical.Input;

namespace YemenTactical.Player
{
    /// <summary>
    /// Deployable tactical micro-recon drone ("Desert Falcon") for scouting rooftops in Old Sana'a,
    /// Shibam mudbrick towers, or sandstorm-obscured valleys. Auto-tags enemy hostiles into ReconTagSystem.
    /// </summary>
    public class TacticalReconDrone : MonoBehaviour
    {
        [Header("Flight & Battery")]
        [SerializeField] private float moveSpeed = 11f;
        [SerializeField] private float verticalSpeed = 6f;
        [SerializeField] private float maxRangeFromOperator = 120f;
        [SerializeField] private float maxBatterySeconds = 25f;

        [Header("Optical Scanner")]
        [SerializeField] private Camera droneCamera;
        [SerializeField] private float scanRadius = 45f;
        [SerializeField] private float scanInterval = 0.35f;
        [SerializeField] private float tagDuration = 14f;
        [SerializeField] private LayerMask enemyMask = ~0;

        private PlayerInputHub _inputHub;
        private TacticalPlayerController _operator;
        private Camera _operatorCamera;
        private float _batteryRemaining;
        private float _nextScanTime;
        private float _yaw;
        private float _pitch;
        private bool _isActive;
        private readonly Collider[] _scanBuffer = new Collider[24];

        public bool IsActive => _isActive;
        public float BatteryNormalized => Mathf.Clamp01(_batteryRemaining / Mathf.Max(1f, maxBatterySeconds));
        public event Action<bool> OnDroneStateChanged;

        public void Deploy(TacticalPlayerController operatorPlayer, PlayerInputHub inputHub, Camera operatorCamera)
        {
            if (_isActive || operatorPlayer == null) return;

            _operator = operatorPlayer;
            _inputHub = inputHub;
            _operatorCamera = operatorCamera;
            _batteryRemaining = maxBatterySeconds;
            _isActive = true;

            transform.position = operatorPlayer.transform.position + operatorPlayer.transform.forward * 1.5f + Vector3.up * 2.2f;
            _yaw = operatorPlayer.transform.eulerAngles.y;
            _pitch = 15f;
            transform.rotation = Quaternion.Euler(_pitch, _yaw, 0f);

            _operator.SetMovementLocked(true);
            if (_operatorCamera != null) _operatorCamera.enabled = false;
            if (droneCamera != null) droneCamera.enabled = true;
            gameObject.SetActive(true);

            OnDroneStateChanged?.Invoke(true);
        }

        public void Recall()
        {
            if (!_isActive) return;
            _isActive = false;

            if (droneCamera != null) droneCamera.enabled = false;
            if (_operatorCamera != null) _operatorCamera.enabled = true;
            if (_operator != null) _operator.SetMovementLocked(false);

            gameObject.SetActive(false);
            OnDroneStateChanged?.Invoke(false);
        }

        private void Update()
        {
            if (!_isActive || _inputHub == null) return;

            _batteryRemaining -= Time.deltaTime;
            var input = _inputHub.Current;

            if (_batteryRemaining <= 0f || input.InteractPressed)
            {
                Recall();
                return;
            }

            _yaw += input.LookDelta.x;
            _pitch = Mathf.Clamp(_pitch - input.LookDelta.y, -25f, 75f);
            transform.rotation = Quaternion.Euler(_pitch, _yaw, 0f);

            Vector3 flatForward = Quaternion.Euler(0f, _yaw, 0f) * Vector3.forward;
            Vector3 flatRight = Quaternion.Euler(0f, _yaw, 0f) * Vector3.right;
            float verticalInput = (input.JumpPressed ? 1f : 0f) - (input.CrouchTogglePressed ? 1f : 0f);

            Vector3 delta = (flatForward * input.Move.y + flatRight * input.Move.x) * (moveSpeed * Time.deltaTime)
                            + Vector3.up * (verticalInput * verticalSpeed * Time.deltaTime);

            Vector3 nextPos = transform.position + delta;
            if (_operator != null && Vector3.Distance(nextPos, _operator.transform.position) <= maxRangeFromOperator)
                transform.position = nextPos;

            if (Time.time >= _nextScanTime)
            {
                _nextScanTime = Time.time + scanInterval;
                ScanForEnemies();
            }
        }

        private void ScanForEnemies()
        {
            int count = Physics.OverlapSphereNonAlloc(transform.position, scanRadius, _scanBuffer, enemyMask);
            for (int i = 0; i < count; i++)
            {
                if (_scanBuffer[i].CompareTag("Enemy"))
                    ReconTagSystem.TagTarget(_scanBuffer[i].transform, tagDuration);
            }
        }
    }
}
