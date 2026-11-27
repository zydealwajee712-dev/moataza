using UnityEngine;
using UnityEngine.UI;
using YemenTactical.Player;
using YemenTactical.Weapons;

namespace YemenTactical.UI
{
    /// <summary>
    /// Renders crisp hitmarker confirmation (white normal / crimson headshot) and
    /// directional damage arc pointing toward incoming gunfire/explosions.
    /// </summary>
    public class HitmarkerAndDamageDirectionUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private ModularWeaponController weaponController;
        [SerializeField] private PlayerHealth playerHealth;
        [SerializeField] private Transform playerTransform;

        [Header("Hitmarker")]
        [SerializeField] private Image hitmarkerImage;
        [SerializeField] private Color normalHitColor = Color.white;
        [SerializeField] private Color headshotColor = new Color(1f, 0.18f, 0.18f, 1f);
        [SerializeField] private float hitmarkerDuration = 0.16f;

        [Header("Directional Damage Arc")]
        [SerializeField] private RectTransform damageArcPivot;
        [SerializeField] private CanvasGroup damageArcGroup;
        [SerializeField] private float damageIndicatorDuration = 1.1f;

        private float _hitmarkerTimer;
        private float _damageArcTimer;
        private Vector3 _lastAttackerPos;

        private void OnEnable()
        {
            if (weaponController != null) weaponController.OnHitConfirmed += ShowHitmarker;
            if (playerHealth != null) playerHealth.OnDamageDirectionReceived += ShowDamageDirection;
        }

        private void OnDisable()
        {
            if (weaponController != null) weaponController.OnHitConfirmed -= ShowHitmarker;
            if (playerHealth != null) playerHealth.OnDamageDirectionReceived -= ShowDamageDirection;
        }

        private void ShowHitmarker(bool isHeadshot)
        {
            if (hitmarkerImage == null) return;
            hitmarkerImage.color = isHeadshot ? headshotColor : normalHitColor;
            hitmarkerImage.enabled = true;
            _hitmarkerTimer = hitmarkerDuration;

            MobileHapticsAndCombatFeedback.Instance?.Trigger(
                isHeadshot ? HapticPulseType.HeadshotConfirm : HapticPulseType.LightShot);
        }

        private void ShowDamageDirection(Vector3 attackerWorldPos)
        {
            _lastAttackerPos = attackerWorldPos;
            _damageArcTimer = damageIndicatorDuration;
            if (damageArcGroup != null) damageArcGroup.alpha = 1f;
        }

        private void Update()
        {
            if (_hitmarkerTimer > 0f)
            {
                _hitmarkerTimer -= Time.deltaTime;
                if (_hitmarkerTimer <= 0f && hitmarkerImage != null)
                    hitmarkerImage.enabled = false;
            }

            if (_damageArcTimer > 0f && damageArcPivot != null && playerTransform != null)
            {
                _damageArcTimer -= Time.deltaTime;
                Vector3 toAttacker = _lastAttackerPos - playerTransform.position;
                toAttacker.y = 0f;

                float signedAngle = Vector3.SignedAngle(playerTransform.forward, toAttacker, Vector3.up);
                damageArcPivot.localRotation = Quaternion.Euler(0f, 0f, -signedAngle);

                if (damageArcGroup != null)
                    damageArcGroup.alpha = Mathf.Clamp01(_damageArcTimer / damageIndicatorDuration);
            }
        }
    }
}
