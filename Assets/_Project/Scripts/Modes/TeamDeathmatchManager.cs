using System;
using System.Collections;
using UnityEngine;
using YemenTactical.AI;
using YemenTactical.Core;
using YemenTactical.Player;

namespace YemenTactical.Modes
{
    public enum SkirmishTeam { CoalitionBlue = 0, HostileRed = 1 }

    /// <summary>
    /// Fast-paced Team Deathmatch / Skirmish manager supporting offline smart AI squads
    /// and a clean hook layer for Netcode for GameObjects multiplayer sync.
    /// </summary>
    public class TeamDeathmatchManager : MonoBehaviour
    {
        [Header("Match Rules")]
        [SerializeField] private int scoreToWin = 40;
        [SerializeField] private float matchDurationSeconds = 480f;
        [SerializeField] private float respawnDelaySeconds = 4f;
        [SerializeField] private int enemiesPerSide = 6;

        [Header("Spawning")]
        [SerializeField] private GameObject hostileBotPrefab;
        [SerializeField] private Transform[] blueSpawnPoints;
        [SerializeField] private Transform[] redSpawnPoints;
        [SerializeField] private PlayerHealth playerHealth;

        private int _blueScore;
        private int _redScore;
        private float _timeRemaining;
        private bool _matchEnded;

        public int BlueScore => _blueScore;
        public int RedScore => _redScore;
        public float TimeRemaining => _timeRemaining;

        public event Action<int, int> OnScoreUpdated;
        public event Action<SkirmishTeam> OnMatchEnded;

        private void OnEnable()
        {
            TacticalEnemyAI.OnEnemyEliminated += HandleHostileEliminated;
            if (playerHealth != null) playerHealth.OnPlayerDied += HandlePlayerDied;
        }

        private void OnDisable()
        {
            TacticalEnemyAI.OnEnemyEliminated -= HandleHostileEliminated;
            if (playerHealth != null) playerHealth.OnPlayerDied -= HandlePlayerDied;
        }

        private void Start()
        {
            _timeRemaining = matchDurationSeconds;
            SpawnInitialRedSquad();
            OnScoreUpdated?.Invoke(_blueScore, _redScore);
        }

        private void Update()
        {
            if (_matchEnded) return;
            _timeRemaining -= Time.deltaTime;
            if (_timeRemaining <= 0f)
            {
                _timeRemaining = 0f;
                FinishMatch(_blueScore >= _redScore ? SkirmishTeam.CoalitionBlue : SkirmishTeam.HostileRed);
            }
        }

        private void SpawnInitialRedSquad()
        {
            if (hostileBotPrefab == null || redSpawnPoints == null || redSpawnPoints.Length == 0) return;
            for (int i = 0; i < enemiesPerSide; i++)
                SpawnRedBot(i % redSpawnPoints.Length);
        }

        private void SpawnRedBot(int spawnIndex)
        {
            Transform sp = redSpawnPoints[spawnIndex % redSpawnPoints.Length];
            var obj = Instantiate(hostileBotPrefab, sp.position, sp.rotation);
            var ai = obj.GetComponent<TacticalEnemyAI>();
            ai?.ConfigureSquad(2, redSpawnPoints);
        }

        private void HandleHostileEliminated(TacticalEnemyAI ai, bool wasHeadshot)
        {
            if (_matchEnded) return;
            _blueScore++;
            OnScoreUpdated?.Invoke(_blueScore, _redScore);

            if (_blueScore >= scoreToWin)
            {
                FinishMatch(SkirmishTeam.CoalitionBlue);
                return;
            }

            StartCoroutine(RespawnBotRoutine());
        }

        private void HandlePlayerDied()
        {
            if (_matchEnded) return;
            _redScore++;
            OnScoreUpdated?.Invoke(_blueScore, _redScore);

            if (_redScore >= scoreToWin)
            {
                FinishMatch(SkirmishTeam.HostileRed);
                return;
            }

            StartCoroutine(RespawnPlayerRoutine());
        }

        private IEnumerator RespawnBotRoutine()
        {
            yield return new WaitForSeconds(respawnDelaySeconds);
            if (!_matchEnded && redSpawnPoints != null && redSpawnPoints.Length > 0)
                SpawnRedBot(UnityEngine.Random.Range(0, redSpawnPoints.Length));
        }

        private IEnumerator RespawnPlayerRoutine()
        {
            yield return new WaitForSeconds(respawnDelaySeconds);
            if (_matchEnded || playerHealth == null) yield break;

            if (blueSpawnPoints != null && blueSpawnPoints.Length > 0)
            {
                Transform sp = blueSpawnPoints[UnityEngine.Random.Range(0, blueSpawnPoints.Length)];
                var cc = playerHealth.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                playerHealth.transform.SetPositionAndRotation(sp.position, sp.rotation);
                if (cc != null) cc.enabled = true;
            }
            playerHealth.ResetVitals();
        }

        private void FinishMatch(SkirmishTeam winner)
        {
            _matchEnded = true;
            bool playerWon = winner == SkirmishTeam.CoalitionBlue;
            SaveSystem.Instance?.AddExperience(playerWon ? 650 : 280, playerWon ? 350 : 120);
            OnMatchEnded?.Invoke(winner);
        }
    }
}
