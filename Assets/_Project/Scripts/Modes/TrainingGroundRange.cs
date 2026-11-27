using System;
using System.Collections;
using UnityEngine;
using YemenTactical.Core;

namespace YemenTactical.Modes
{
    /// <summary>
    /// Interactive steel target for the Training Ground shooting range (25m–200m).
    /// Tracks damage, headshots, knockdown/pop-up animation, and broadcasts range telemetry.
    /// </summary>
    public class ReactiveRangeTarget : MonoBehaviour, IDamageable
    {
        [SerializeField] private float maxHealth = 100f;
        [SerializeField] private float resetDelay = 2.4f;
        [SerializeField] private float rangeMeters = 50f;
        [SerializeField] private bool moveSideToSide = false;
        [SerializeField] private float patrolWidth = 4f;
        [SerializeField] private float patrolSpeed = 2.2f;
        [SerializeField] private AudioClip steelPingClip;

        private float _health;
        private bool _knockedDown;
        private Vector3 _originPos;
        private Quaternion _uprightRot;

        public float CurrentHealth => _health;
        public float MaxHealth => maxHealth;
        public bool IsAlive => !_knockedDown;

        public static event Action<float, float, bool> OnTargetHitTelemetry; // damage, distanceMeters, isHeadshot

        private void Awake()
        {
            _health = maxHealth;
            _originPos = transform.position;
            _uprightRot = transform.rotation;
        }

        private void Update()
        {
            if (!moveSideToSide || _knockedDown) return;
            float offset = Mathf.Sin(Time.time * patrolSpeed) * patrolWidth;
            transform.position = _originPos + transform.right * offset;
        }

        public void ApplyDamage(float amount, Vector3 hitPoint, Vector3 hitNormal, GameObject instigator, bool isHeadshot, DamageType damageType = DamageType.Bullet)
        {
            if (_knockedDown) return;

            _health -= amount;
            if (steelPingClip != null) AudioSource.PlayClipAtPoint(steelPingClip, hitPoint, 0.85f);
            OnTargetHitTelemetry?.Invoke(amount, rangeMeters, isHeadshot);

            if (_health <= 0f)
                StartCoroutine(KnockdownAndResetRoutine());
        }

        private IEnumerator KnockdownAndResetRoutine()
        {
            _knockedDown = true;
            transform.rotation = _uprightRot * Quaternion.Euler(85f, 0f, 0f);
            yield return new WaitForSeconds(resetDelay);

            _health = maxHealth;
            transform.rotation = _uprightRot;
            _knockedDown = false;
        }
    }

    public class TrainingGroundRange : MonoBehaviour
    {
        public float TotalDamageDealt { get; private set; }
        public int TotalHits { get; private set; }
        public int TotalHeadshots { get; private set; }

        public event Action<float, int, int> OnRangeStatsUpdated;

        private void OnEnable() => ReactiveRangeTarget.OnTargetHitTelemetry += RecordHit;
        private void OnDisable() => ReactiveRangeTarget.OnTargetHitTelemetry -= RecordHit;

        private void RecordHit(float damage, float distance, bool isHeadshot)
        {
            TotalDamageDealt += damage;
            TotalHits++;
            if (isHeadshot) TotalHeadshots++;
            OnRangeStatsUpdated?.Invoke(TotalDamageDealt, TotalHits, TotalHeadshots);
        }

        public void ResetStats()
        {
            TotalDamageDealt = 0f;
            TotalHits = 0;
            TotalHeadshots = 0;
            OnRangeStatsUpdated?.Invoke(0f, 0, 0);
        }
    }
}
