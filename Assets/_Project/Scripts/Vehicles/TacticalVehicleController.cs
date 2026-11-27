using UnityEngine;
using YemenTactical.Core;
using YemenTactical.Input;
using YemenTactical.Player;

namespace YemenTactical.Vehicles
{
    /// <summary>
    /// Drivable 4x4 Tactical Pickup / Light Armored Vehicle (LAV) controller for Shibam, Aden, and Taiz maps.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class TacticalVehicleController : MonoBehaviour, IInteractable
    {
        [Header("Wheel Colliders (4x4)")]
        [SerializeField] private WheelCollider frontLeftWheel;
        [SerializeField] private WheelCollider frontRightWheel;
        [SerializeField] private WheelCollider rearLeftWheel;
        [SerializeField] private WheelCollider rearRightWheel;

        [Header("Wheel Visual Meshes")]
        [SerializeField] private Transform frontLeftMesh;
        [SerializeField] private Transform frontRightMesh;
        [SerializeField] private Transform rearLeftMesh;
        [SerializeField] private Transform rearRightMesh;

        [Header("Driving Dynamics")]
        [SerializeField] private float motorTorque = 1800f;
        [SerializeField] private float brakeTorque = 3200f;
        [SerializeField] private float maxSteerAngle = 32f;
        [SerializeField] private float engineNoiseRadius = 35f;

        [Header("Seats")]
        [SerializeField] private Transform driverSeatAnchor;
        [SerializeField] private Transform exitAnchor;

        private TacticalPlayerController _driver;
        private PlayerInputHub _inputHub;
        private float _noiseTimer;

        public bool HasDriver => _driver != null;
        public string InteractionPromptKey => HasDriver ? "hud_exit_vehicle" : "hud_enter_vehicle";

        public void Interact(GameObject interactor)
        {
            if (HasDriver)
            {
                ExitVehicle();
                return;
            }

            var player = interactor.GetComponent<TacticalPlayerController>();
            var input = interactor.GetComponent<PlayerInputHub>();
            if (player != null && input != null)
                EnterVehicle(player, input);
        }

        private void EnterVehicle(TacticalPlayerController player, PlayerInputHub input)
        {
            _driver = player;
            _inputHub = input;
            _driver.SetMovementLocked(true);

            if (driverSeatAnchor != null)
            {
                _driver.transform.SetParent(driverSeatAnchor);
                _driver.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            }
        }

        public void ExitVehicle()
        {
            if (_driver == null) return;
            _driver.transform.SetParent(null);
            if (exitAnchor != null)
                _driver.transform.position = exitAnchor.position;
            _driver.SetMovementLocked(false);

            ApplyBrakes(brakeTorque);
            _driver = null;
            _inputHub = null;
        }

        private void Update()
        {
            if (!HasDriver || _inputHub == null) return;

            if (_inputHub.Current.InteractPressed)
            {
                ExitVehicle();
                return;
            }

            _noiseTimer -= Time.deltaTime;
            if (_noiseTimer <= 0f)
            {
                _noiseTimer = 0.8f;
                CombatNoiseBus.Emit(transform.position, engineNoiseRadius, NoiseType.Vehicle, _driver.gameObject);
            }
        }

        private void FixedUpdate()
        {
            if (!HasDriver || _inputHub == null) return;

            Vector2 move = _inputHub.Current.Move;
            float steer = move.x * maxSteerAngle;
            float throttle = move.y * motorTorque;

            if (frontLeftWheel != null) frontLeftWheel.steerAngle = steer;
            if (frontRightWheel != null) frontRightWheel.steerAngle = steer;

            // 4x4 AWD torque distribution
            ApplyMotor(throttle);
            ApplyBrakes(Mathf.Abs(move.y) < 0.05f ? brakeTorque * 0.35f : 0f);

            SyncWheelVisual(frontLeftWheel, frontLeftMesh);
            SyncWheelVisual(frontRightWheel, frontRightMesh);
            SyncWheelVisual(rearLeftWheel, rearLeftMesh);
            SyncWheelVisual(rearRightWheel, rearRightMesh);
        }

        private void ApplyMotor(float torque)
        {
            if (frontLeftWheel != null) frontLeftWheel.motorTorque = torque;
            if (frontRightWheel != null) frontRightWheel.motorTorque = torque;
            if (rearLeftWheel != null) rearLeftWheel.motorTorque = torque;
            if (rearRightWheel != null) rearRightWheel.motorTorque = torque;
        }

        private void ApplyBrakes(float brake)
        {
            if (frontLeftWheel != null) frontLeftWheel.brakeTorque = brake;
            if (frontRightWheel != null) frontRightWheel.brakeTorque = brake;
            if (rearLeftWheel != null) rearLeftWheel.brakeTorque = brake;
            if (rearRightWheel != null) rearRightWheel.brakeTorque = brake;
        }

        private static void SyncWheelVisual(WheelCollider col, Transform mesh)
        {
            if (col == null || mesh == null) return;
            col.GetWorldPose(out Vector3 pos, out Quaternion rot);
            mesh.SetPositionAndRotation(pos, rot);
        }
    }
}
