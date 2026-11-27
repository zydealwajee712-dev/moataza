using System;
using UnityEngine;
using YemenTactical.AI;
using YemenTactical.Core;
using YemenTactical.Player;

namespace YemenTactical.Modes
{
    public enum TacticalSupportType { UavReconSweep, SmokeCurtainBarrage, SupplyMedkitDrop }

    /// <summary>
    /// Rewards tactical kill-streaks with battlefield support call-ins (UAV scan, Smoke screen, Supply drop).
    /// </summary>
    public class TacticalSupportSystem : MonoBehaviour
    {
        [SerializeField] private int killsForUav = 3;
        [SerializeField] private int killsForSmokeBarrage = 5;
        [SerializeField] private int killsForSupplyDrop = 7;
        [SerializeField] private GameObject smokeCurtainVfxPrefab;
        [SerializeField] private PlayerHealth playerHealth;

        private int _currentStreak;
        private bool _uavReady;
        private bool _smokeReady;
        private bool _supplyReady;

        public int CurrentStreak => _currentStreak;
        public event Action<TacticalSupportType, bool> OnSupportAvailabilityChanged;

        private void OnEnable()
        {
            TacticalEnemyAI.OnEnemyEliminated += HandleKill;
            if (playerHealth != null) playerHealth.OnPlayerDied += ResetStreak;
        }

        private void OnDisable()
        {
            TacticalEnemyAI.OnEnemyEliminated -= HandleKill;
            if (playerHealth != null) playerHealth.OnPlayerDied -= ResetStreak;
        }

        private void HandleKill(TacticalEnemyAI ai, bool headshot)
        {
            _currentStreak++;
            if (_currentStreak == killsForUav) { _uavReady = true; OnSupportAvailabilityChanged?.Invoke(TacticalSupportType.UavReconSweep, true); }
            if (_currentStreak == killsForSmokeBarrage) { _smokeReady = true; OnSupportAvailabilityChanged?.Invoke(TacticalSupportType.SmokeCurtainBarrage, true); }
            if (_currentStreak == killsForSupplyDrop) { _supplyReady = true; OnSupportAvailabilityChanged?.Invoke(TacticalSupportType.SupplyMedkitDrop, true); }
        }

        private void ResetStreak() => _currentStreak = 0;

        public bool TryActivateUavSweep()
        {
            if (!_uavReady) return false;
            _uavReady = false;
            OnSupportAvailabilityChanged?.Invoke(TacticalSupportType.UavReconSweep, false);

            var enemies = FindObjectsByType<TacticalEnemyAI>(FindObjectsSortMode.None);
            for (int i = 0; i < enemies.Length; i++)
            {
                if (enemies[i].IsAlive)
                    ReconTagSystem.TagTarget(enemies[i].transform, 15f, isHighValue: true);
            }
            return true;
        }

        public bool TryCallSmokeBarrage(Vector3 targetPosition)
        {
            if (!_smokeReady) return false;
            _smokeReady = false;
            OnSupportAvailabilityChanged?.Invoke(TacticalSupportType.SmokeCurtainBarrage, false);

            if (smokeCurtainVfxPrefab != null)
            {
                if (LightweightObjectPool.Instance != null)
                    LightweightObjectPool.Instance.Spawn(smokeCurtainVfxPrefab, targetPosition, Quaternion.identity);
                else
                    Instantiate(smokeCurtainVfxPrefab, targetPosition, Quaternion.identity);
            }

            CombatNoiseBus.Emit(targetPosition, 35f, NoiseType.Explosion, gameObject);
            return true;
        }

        public bool TryCallSupplyDrop()
        {
            if (!_supplyReady || playerHealth == null) return false;
            _supplyReady = false;
            OnSupportAvailabilityChanged?.Invoke(TacticalSupportType.SupplyMedkitDrop, false);

            playerHealth.AddMedkit(2);
            playerHealth.RefillArmor(50f);
            return true;
        }
    }
}
