using System;
using System.Collections;
using UnityEngine;
using YemenTactical.Core;

namespace YemenTactical.Player
{
    public class PlayerHealth : MonoBehaviour, IDamageable
    {
        [Header("Vitals")]
        [SerializeField] private float maxHealth = 100f;
        [SerializeField] private float maxArmor = 50f;
        [SerializeField] private int startingMedkits = 2;
        [SerializeField] private float medkitHealAmount = 55f;
        [SerializeField] private float medkitChannelDuration = 3.0f;

        private float _health;
        private float _armor;
        private int _medkits;
        private bool _isHealing;

        public float CurrentHealth => _health;
        public float MaxHealth => maxHealth;
        public float CurrentArmor => _armor;
        public int MedkitsRemaining => _medkits;
        public bool IsAlive => _health > 0f;
        public bool IsHealing => _isHealing;

        public event Action<float, float> OnHealthChanged;
        public event Action<float, float> OnArmorChanged;
        public event Action<Vector3> OnDamageDirectionReceived;
        public event Action OnPlayerDied;
        public event Action<bool> OnHealingStateChanged;

        private void Awake()
        {
            ResetVitals();
        }

        public void ResetVitals()
        {
            _health = maxHealth;
            _armor = maxArmor;
            _medkits = startingMedkits;
            _isHealing = false;
            OnHealthChanged?.Invoke(_health, maxHealth);
            OnArmorChanged?.Invoke(_armor, maxArmor);
        }

        public void ApplyDamage(float amount, Vector3 hitPoint, Vector3 hitNormal, GameObject instigator, bool isHeadshot, DamageType damageType = DamageType.Bullet)
        {
            if (!IsAlive) return;

            float remaining = amount;
            if (_armor > 0f && damageType != DamageType.Fall)
            {
                float absorbed = Mathf.Min(_armor, remaining * 0.55f);
                _armor -= absorbed;
                remaining -= absorbed;
                OnArmorChanged?.Invoke(_armor, maxArmor);
            }

            _health = Mathf.Max(0f, _health - remaining);
            OnHealthChanged?.Invoke(_health, maxHealth);

            if (instigator != null)
                OnDamageDirectionReceived?.Invoke(instigator.transform.position);

            if (_health <= 0f)
                OnPlayerDied?.Invoke();
        }

        public void TryUseMedkit()
        {
            if (!IsAlive || _isHealing || _medkits <= 0 || _health >= maxHealth) return;
            StartCoroutine(MedkitRoutine());
        }

        public void AddMedkit(int count = 1) => _medkits += Mathf.Max(0, count);

        public void RefillArmor(float amount)
        {
            _armor = Mathf.Min(maxArmor, _armor + amount);
            OnArmorChanged?.Invoke(_armor, maxArmor);
        }

        private IEnumerator MedkitRoutine()
        {
            _isHealing = true;
            OnHealingStateChanged?.Invoke(true);
            yield return new WaitForSeconds(medkitChannelDuration);

            if (IsAlive)
            {
                _medkits--;
                _health = Mathf.Min(maxHealth, _health + medkitHealAmount);
                OnHealthChanged?.Invoke(_health, maxHealth);
            }

            _isHealing = false;
            OnHealingStateChanged?.Invoke(false);
        }
    }
}
