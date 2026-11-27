using UnityEngine;
using UnityEngine.Rendering;
using YemenTactical.Input;

namespace YemenTactical.Player
{
    public enum CameraPerspective { FirstPerson, ThirdPerson }

    public class CameraPerspectiveController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private PlayerInputHub inputHub;
        [SerializeField] private Transform cameraPivot;
        [SerializeField] private Camera mainCamera;
        [SerializeField] private GameObject fpsArmsRoot;
        [SerializeField] private Renderer[] tpsBodyRenderers;
        [SerializeField] private LayerMask wallCollisionMask = ~0;

        [Header("TPS Shoulder Settings")]
        [SerializeField] private Vector3 tpsHipOffset = new Vector3(0.55f, 0.12f, -2.5f);
        [SerializeField] private Vector3 tpsAdsOffset = new Vector3(0.45f, 0.08f, -1.35f);
        [SerializeField] private float collisionRadius = 0.22f;
        [SerializeField] private float transitionSpeed = 12f;

        [Header("FOV Settings")]
        [SerializeField] private float hipFov = 68f;
        [SerializeField] private float currentAdsFov = 45f;
        [SerializeField] private float fovLerpSpeed = 14f;

        private CameraPerspective _perspective = CameraPerspective.FirstPerson;
        private Vector3 _currentLocalOffset;

        public CameraPerspective CurrentPerspective => _perspective;
        public Camera MainCamera => mainCamera;

        private void Start()
        {
            if (mainCamera == null) mainCamera = Camera.main;
            ApplyPerspectiveVisuals();
        }

        private void LateUpdate()
        {
            if (inputHub == null || cameraPivot == null || mainCamera == null) return;

            var input = inputHub.Current;

            if (input.CameraTogglePressed)
            {
                _perspective = _perspective == CameraPerspective.FirstPerson
                    ? CameraPerspective.ThirdPerson
                    : CameraPerspective.FirstPerson;
                ApplyPerspectiveVisuals();
            }

            Vector3 desiredOffset = Vector3.zero;
            if (_perspective == CameraPerspective.ThirdPerson)
            {
                desiredOffset = input.AimHeld ? tpsAdsOffset : tpsHipOffset;
                if (input.PeekAxis < -0.1f) desiredOffset.x = -Mathf.Abs(desiredOffset.x);
            }

            _currentLocalOffset = Vector3.Lerp(_currentLocalOffset, desiredOffset, Time.deltaTime * transitionSpeed);

            Vector3 desiredWorldPos = cameraPivot.TransformPoint(_currentLocalOffset);
            Vector3 pivotPos = cameraPivot.position;
            Vector3 dir = desiredWorldPos - pivotPos;
            float dist = dir.magnitude;

            if (dist > 0.05f && Physics.SphereCast(pivotPos, collisionRadius, dir.normalized, out RaycastHit hit, dist, wallCollisionMask))
            {
                mainCamera.transform.position = pivotPos + dir.normalized * Mathf.Max(0.1f, hit.distance - 0.05f);
            }
            else
            {
                mainCamera.transform.position = desiredWorldPos;
            }

            mainCamera.transform.rotation = cameraPivot.rotation;

            float targetFov = input.AimHeld ? currentAdsFov : hipFov;
            mainCamera.fieldOfView = Mathf.Lerp(mainCamera.fieldOfView, targetFov, Time.deltaTime * fovLerpSpeed);
        }

        public void SetWeaponAdsFov(float adsFov) => currentAdsFov = Mathf.Clamp(adsFov, 12f, 65f);

        private void ApplyPerspectiveVisuals()
        {
            bool isFps = _perspective == CameraPerspective.FirstPerson;
            if (fpsArmsRoot != null) fpsArmsRoot.SetActive(isFps);

            if (tpsBodyRenderers == null) return;
            ShadowCastingMode bodyMode = isFps ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
            for (int i = 0; i < tpsBodyRenderers.Length; i++)
            {
                if (tpsBodyRenderers[i] != null)
                    tpsBodyRenderers[i].shadowCastingMode = bodyMode;
            }
        }
    }
}
