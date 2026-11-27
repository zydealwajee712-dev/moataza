using System;
using System.Collections;
using UnityEngine;
using YemenTactical.AI;
using YemenTactical.Core;

namespace YemenTactical.Modes
{
    /// <summary>
    /// Escalating Survival Wave Mode with in-match tactical supply economy and XP progression.
    /// </summary>
    public class SurvivalWaveManager : MonoBehaviour
    {
        [Header("Wave Configuration")]
        [SerializeField] private GameObject enemyPrefab;
        [SerializeField] private Transform[] spawnPoints;
        [SerializeField] private int startingEnemiesPerWave = 4;
        [SerializeField] private int enemiesAddedPerWave = 2;
        [SerializeField] private float intermissionSeconds = 12f;
        [SerializeField] private int creditsPerKill = 120;
        [SerializeField] private int headshotBonusCredits = 40;

        private int _currentWave;
        private int _enemiesAlive;
        private int _inMatchCredits;
        private bool _waveActive;

        public int CurrentWave => _currentWave;
        public int EnemiesAlive => _enemiesAlive;
        public int InMatchCredits => _inMatchCredits;

        public event Action<int, int> OnWaveStarted;      // waveIndex, totalEnemies
        public event Action<int> OnIntermissionStarted;   // secondsUntilNextWave
        public event Action<int> OnCreditsChanged;

        private void OnEnable() => TacticalEnemyAI.OnEnemyEliminated += HandleEnemyEliminated;
        private void OnDisable() => TacticalEnemyAI.OnEnemyEliminated -= HandleEnemyEliminated;

        private void Start()
        {
            _inMatchCredits = 250;
            OnCreditsChanged?.Invoke(_inMatchCredits);
            if (enemyPrefab != null && spawnPoints != null && spawnPoints.Length > 0)
                StartCoroutine(WaveLoopRoutine());
        }

        public bool TrySpendCredits(int cost)
        {
            if (_inMatchCredits < cost) return false;
            _inMatchCredits -= cost;
            OnCreditsChanged?.Invoke(_inMatchCredits);
            return true;
        }

        private IEnumerator WaveLoopRoutine()
        {
            while (true)
            {
                _currentWave++;
                int count = startingEnemiesPerWave + (_currentWave - 1) * enemiesAddedPerWave;
                float healthScale = 1f + (_currentWave - 1) * 0.12f;

                _enemiesAlive = count;
                _waveActive = true;
                OnWaveStarted?.Invoke(_currentWave, count);

                for (int i = 0; i < count; i++)
                {
                    Transform sp = spawnPoints[i % spawnPoints.Length];
                    GameObject enemyObj = Instantiate(enemyPrefab, sp.position, sp.rotation);
                    var ai = enemyObj.GetComponent<TacticalEnemyAI>();
                    ai?.ConfigureSquad(_currentWave, spawnPoints, healthScale);
                    yield return new WaitForSeconds(0.45f);
                }

                while (_enemiesAlive > 0)
                    yield return null;

                _waveActive = false;
                SaveSystem.Instance?.AddExperience(200 * _currentWave, 100 * _currentWave);
                SaveSystem.Instance?.RecordMissionProgress("daily_sanaa_waves", 1);

                OnIntermissionStarted?.Invoke(Mathf.RoundToInt(intermissionSeconds));
                yield return new WaitForSeconds(intermissionSeconds);
            }
        }

        private void HandleEnemyEliminated(TacticalEnemyAI ai, bool wasHeadshot)
        {
            if (!_waveActive) return;

            _enemiesAlive = Mathf.Max(0, _enemiesAlive - 1);
            int earned = creditsPerKill + (wasHeadshot ? headshotBonusCredits : 0);
            _inMatchCredits += earned;
            OnCreditsChanged?.Invoke(_inMatchCredits);

            SaveSystem.Instance?.AddExperience(wasHeadshot ? 75 : 50, 15);
            SaveSystem.Instance?.RecordMissionProgress("daily_eliminations", 1);
            if (wasHeadshot) SaveSystem.Instance?.RecordMissionProgress("daily_headshots", 1);
        }
    }
}
